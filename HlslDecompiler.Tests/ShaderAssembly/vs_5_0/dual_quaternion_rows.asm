vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[260], dynamicIndexed
dcl_input v0.xyz
dcl_input v1.xyz
dcl_input v2.xy
dcl_input v3.xy
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_temps 4
ishl r0.xy, v2.xy, l(2, 2, 0, 0)
mov r1.x, cb0[r0.x].x
mov r1.y, cb0[r0.x + 1].x
mov r1.z, cb0[r0.x + 2].x
mov r1.w, cb0[r0.x + 3].x
mov r2.x, cb0[r0.y].x
mov r2.y, cb0[r0.y + 1].x
mov r2.z, cb0[r0.y + 2].x
mov r2.w, cb0[r0.y + 3].x
dp4 r0.z, r2, r1
lt r0.z, r0.z, l(0)
mov r1.x, cb0[r0.y].y
mov r1.y, cb0[r0.y + 1].y
mov r1.z, cb0[r0.y + 2].y
mov r1.w, cb0[r0.y + 3].y
movc r1, r0.z, -r1, r1
movc r2, r0.z, -r2, r2
mul r3.x, v3.x, cb0[r0.x].y
mul r3.y, v3.x, cb0[r0.x + 1].y
mul r3.z, v3.x, cb0[r0.x + 2].y
mul r3.w, v3.x, cb0[r0.x + 3].y
mad r1, r1, v3.y, r3
mul r3.x, v3.x, cb0[r0.x].x
mul r3.y, v3.x, cb0[r0.x + 1].x
mul r3.z, v3.x, cb0[r0.x + 2].x
mul r3.w, v3.x, cb0[r0.x + 3].x
mad r0, r2, v3.y, r3
dp4 r2.x, r0, r0
sqrt r2.x, r2.x
div r1, r1, r2.x
div r0, r0, r2.x
mul r2.xyz, r0.xyz, r1.www
mad r2.xyz, r0.www, r1.xyz, -r2.xyz
mul r3.xyz, r1.yzx, r0.zxy
mad r1.xyz, r0.yzx, r1.zxy, -r3.xyz
add r1.xyz, r1.xyz, r2.xyz
mul r2.xyz, r0.xyz, v0.zxy
mad r2.xyz, r0.zxy, v0.xyz, -r2.xyz
mad r2.xyz, r0.www, v0.yzx, r2.xyz
mul r3.xyz, r0.zxy, r2.xyz
mad r2.xyz, r0.yzx, r2.yzx, -r3.xyz
mad r2.xyz, r2.xyz, l(2, 2, 2, 0), v0.xyz
mad r1.xyz, r1.xyz, l(2, 2, 2, 0), r2.xyz
mov r1.w, l(1)
dp4 o0.x, r1, cb0[256]
dp4 o0.y, r1, cb0[257]
dp4 o0.z, r1, cb0[258]
dp4 o0.w, r1, cb0[259]
mul r1.xyz, r0.xyz, v1.zxy
mad r1.xyz, r0.zxy, v1.xyz, -r1.xyz
mad r1.xyz, r0.www, v1.yzx, r1.xyz
mul r2.xyz, r0.zxy, r1.xyz
mad r0.xyz, r0.yzx, r1.yzx, -r2.xyz
mad o1.xyz, r0.xyz, l(2, 2, 2, 0), v1.xyz
ret
