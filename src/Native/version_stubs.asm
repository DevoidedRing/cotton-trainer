EXTERN ResolveVersionExports:PROC
EXTERN g_ver:QWORD

.code

VSTUB MACRO name, idx
    LOCAL go
name PROC
    mov rax, qword ptr [g_ver + idx*8]
    test rax, rax
    jnz go
    push rcx
    push rdx
    push r8
    push r9
    sub rsp, 28h
    call ResolveVersionExports
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    mov rax, qword ptr [g_ver + idx*8]
go:
    jmp rax
name ENDP
ENDM

VSTUB V_GetFileVersionInfoA, 0
VSTUB V_GetFileVersionInfoByHandle, 1
VSTUB V_GetFileVersionInfoExA, 2
VSTUB V_GetFileVersionInfoExW, 3
VSTUB V_GetFileVersionInfoSizeA, 4
VSTUB V_GetFileVersionInfoSizeExA, 5
VSTUB V_GetFileVersionInfoSizeExW, 6
VSTUB V_GetFileVersionInfoSizeW, 7
VSTUB V_GetFileVersionInfoW, 8
VSTUB V_VerFindFileA, 9
VSTUB V_VerFindFileW, 10
VSTUB V_VerInstallFileA, 11
VSTUB V_VerInstallFileW, 12
VSTUB V_VerQueryValueA, 13
VSTUB V_VerQueryValueW, 14

END
