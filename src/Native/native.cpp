#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <string.h>
#include <wchar.h>
#include "shared.h"

static ChnHeader* g_hdr;
static ChnCmd* g_cmds;
static ChnSlot* g_slots;
static volatile LONG g_busy;

static int SafeCopy(void* dst, const void* src, uint32_t n)
{
    __try { memcpy(dst, src, n); return 1; }
    __except (EXCEPTION_EXECUTE_HANDLER) { return 0; }
}
static int Plausible(uint64_t a, uint32_t n)
{
    return a >= 0x10000ull && a + n <= 0x7FFFFFFFFFFFull && n > 0;
}

extern "C" __declspec(dllexport) void FrameTick(uint64_t player)
{
    ChnHeader* h = g_hdr;
    if (!h || !h->enabled) return;
    if (InterlockedCompareExchange(&g_busy, 1, 0) != 0) { h->busySkips++; return; }

    h->player = player;
    uint64_t frame = h->frame + 1;

    uint32_t tail = h->tail;
    uint32_t head = h->head;
    MemoryBarrier();
    uint32_t guard = 0;
    while (tail != head && guard++ < CHN_CMD_COUNT)
    {
        ChnCmd* c = &g_cmds[tail % CHN_CMD_COUNT];
        uint32_t n = c->len;
        if (n <= CHN_CMD_DATA && Plausible(c->addr, n))
        {
            if (!SafeCopy((void*)c->addr, c->data, n)) h->cmdFaults++;
        }
        tail++;
    }
    MemoryBarrier();
    h->tail = tail;

    for (uint32_t i = 0; i < CHN_SLOT_COUNT; i++)
    {
        ChnSlot* s = &g_slots[i];
        if (!s->active) continue;
        uint32_t g = s->gen;
        MemoryBarrier();
        uint64_t a = s->addr; uint32_t n = s->len;
        if (n == 0 || n > CHN_SLOT_DATA || !Plausible(a, n)) continue;
        s->seq = s->seq + 1;
        MemoryBarrier();
        int ok = SafeCopy(s->data, (const void*)a, n);
        if (!ok) h->readFaults++;
        s->ok = (uint32_t)ok; s->dataGen = g; s->frame = frame;
        MemoryBarrier();
        s->seq = s->seq + 1;
    }

    h->tickMs = GetTickCount64();
    MemoryBarrier();
    h->frame = frame;
    InterlockedExchange(&g_busy, 0);
}

static void OpenShared(HMODULE self)
{
    wchar_t name[64];
    swprintf_s(name, L"Local\\CottonHubNative.%lu", GetCurrentProcessId());
    HANDLE m = CreateFileMappingW(INVALID_HANDLE_VALUE, NULL, PAGE_READWRITE, 0, CHN_MAP_SIZE, name);
    if (!m) return;
    bool existed = GetLastError() == ERROR_ALREADY_EXISTS;
    void* v = MapViewOfFile(m, FILE_MAP_ALL_ACCESS, 0, 0, CHN_MAP_SIZE);
    if (!v) { CloseHandle(m); return; }
    if (existed) { UnmapViewOfFile(v); CloseHandle(m); return; }
    g_hdr = (ChnHeader*)v;
    g_cmds = (ChnCmd*)((uint8_t*)v + CHN_OFF_CMDS);
    g_slots = (ChnSlot*)((uint8_t*)v + CHN_OFF_SLOTS);

    wchar_t path[MAX_PATH] = {};
    GetModuleFileNameW(self, path, MAX_PATH);
    const wchar_t* file = wcsrchr(path, L'\\'); file = file ? file + 1 : path;

    g_hdr->version = CHN_VERSION;
    g_hdr->frameTick = (uint64_t)&FrameTick;
    g_hdr->loadedAs = _wcsicmp(file, L"version.dll") == 0 ? 1u : 2u;
    g_hdr->slotCount = CHN_SLOT_COUNT;
    g_hdr->cmdCount = CHN_CMD_COUNT;
    MemoryBarrier();
    g_hdr->magic = CHN_MAGIC;
}

extern "C" void* g_ver[15];
void* g_ver[15];
static const char* const kVerNames[15] = {
    "GetFileVersionInfoA", "GetFileVersionInfoByHandle", "GetFileVersionInfoExA", "GetFileVersionInfoExW",
    "GetFileVersionInfoSizeA", "GetFileVersionInfoSizeExA", "GetFileVersionInfoSizeExW", "GetFileVersionInfoSizeW",
    "GetFileVersionInfoW", "VerFindFileA", "VerFindFileW", "VerInstallFileA", "VerInstallFileW",
    "VerQueryValueA", "VerQueryValueW" };
static INIT_ONCE g_verOnce = INIT_ONCE_STATIC_INIT;

static ULONG_PTR WINAPI VerMissing() { SetLastError(ERROR_PROC_NOT_FOUND); return 0; }

static BOOL CALLBACK ResolveOnce(PINIT_ONCE, PVOID, PVOID*)
{
    wchar_t p[MAX_PATH];
    UINT n = GetSystemDirectoryW(p, MAX_PATH);
    HMODULE real = NULL;
    if (n > 0 && n < MAX_PATH - 16) { wcscat_s(p, L"\\version.dll"); real = LoadLibraryW(p); }
    for (int i = 0; i < 15; i++)
    {
        void* f = real ? (void*)GetProcAddress(real, kVerNames[i]) : NULL;
        g_ver[i] = f ? f : (void*)&VerMissing;
    }
    return TRUE;
}
extern "C" void ResolveVersionExports() { InitOnceExecuteOnce(&g_verOnce, ResolveOnce, NULL, NULL); }

BOOL APIENTRY DllMain(HMODULE self, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        DisableThreadLibraryCalls(self);
        HMODULE pinned;
        GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_PIN, (LPCWSTR)&FrameTick, &pinned);
        OpenShared(self);
    }
    return TRUE;
}
