#pragma once
#include <stdint.h>

#define CHN_MAGIC       0x564E4843u
#define CHN_VERSION     1u
#define CHN_NAME_FMT    L"Local\\CottonHubNative.%lu"

#define CHN_CMD_COUNT   256u
#define CHN_CMD_DATA    48u
#define CHN_SLOT_COUNT  1024u
#define CHN_SLOT_DATA   0x200u

#define CHN_OFF_CMDS    0x1000u
#define CHN_OFF_SLOTS   0x5000u
#define CHN_MAP_SIZE    (CHN_OFF_SLOTS + CHN_SLOT_COUNT * 0x230u)

#pragma pack(push, 1)
typedef struct ChnHeader {
    uint32_t magic;
    uint32_t version;
    volatile uint64_t frame;
    uint64_t player;
    uint64_t frameTick;
    volatile uint64_t tickMs;
    uint32_t cmdFaults;
    uint32_t readFaults;
    uint32_t busySkips;
    uint32_t loadedAs;
    volatile uint32_t enabled;
    uint32_t slotCount;
    uint32_t cmdCount;
    uint32_t pad44;
    volatile uint32_t head;
    volatile uint32_t tail;
} ChnHeader;

typedef struct ChnCmd {
    uint32_t len;
    uint32_t pad;
    uint64_t addr;
    uint8_t  data[CHN_CMD_DATA];
} ChnCmd;

typedef struct ChnSlot {
    volatile uint32_t active;
    uint32_t len;
    uint64_t addr;
    volatile uint32_t seq;
    uint32_t ok;
    volatile uint32_t gen;
    uint32_t dataGen;
    uint64_t frame;
    uint64_t pad28;
    uint8_t  data[CHN_SLOT_DATA];
} ChnSlot;
#pragma pack(pop)

static_assert(sizeof(ChnHeader) == 0x50, "header");
static_assert(sizeof(ChnCmd) == 0x40, "cmd");
static_assert(sizeof(ChnSlot) == 0x230, "slot");
