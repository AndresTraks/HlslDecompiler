vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[132], dynamicIndexed
dcl_input v0.xyz
dcl_input v1
dcl_input v2
dcl_output_siv o0, position
dcl_temps 4
ishl r0, v1, l(2, 2, 2, 2)
mov r1.xyz, v0.xyz
mov r1.w, l(1)
dp4 r2.x, r1, cb0[r0.y]
dp4 r2.y, r1, cb0[r0.y + 1]
dp4 r2.z, r1, cb0[r0.y + 2]
dp4 r2.w, r1, cb0[r0.y + 3]
mul r2, r2, v2.y
dp4 r3.x, r1, cb0[r0.x]
dp4 r3.y, r1, cb0[r0.x + 1]
dp4 r3.z, r1, cb0[r0.x + 2]
dp4 r3.w, r1, cb0[r0.x + 3]
mad r2, r3, v2.x, r2
dp4 r3.x, r1, cb0[r0.z]
dp4 r3.y, r1, cb0[r0.z + 1]
dp4 r3.z, r1, cb0[r0.z + 2]
dp4 r3.w, r1, cb0[r0.z + 3]
mad r2, r3, v2.z, r2
dp4 r3.x, r1, cb0[r0.w]
dp4 r3.y, r1, cb0[r0.w + 1]
dp4 r3.z, r1, cb0[r0.w + 2]
dp4 r3.w, r1, cb0[r0.w + 3]
mad r0, r3, v2.w, r2
dp4 o0.x, r0, cb0[128]
dp4 o0.y, r0, cb0[129]
dp4 o0.z, r0, cb0[130]
dp4 o0.w, r0, cb0[131]
ret
