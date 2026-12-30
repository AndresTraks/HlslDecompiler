vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[260], dynamicIndexed
dcl_input v0.xyz
dcl_input v1
dcl_input v2
dcl_output_siv o0, position
dcl_temps 7
ishl r0, v1, l(2, 2, 2, 2)
mov r1.x, cb0[r0.y + 4].x
mov r1.y, cb0[r0.y + 5].x
mov r1.z, cb0[r0.y + 6].x
mov r1.w, cb0[r0.y + 7].x
mov r2.x, cb0[r0.x + 4].x
mov r2.y, cb0[r0.x + 5].x
mov r2.z, cb0[r0.x + 6].x
mov r2.w, cb0[r0.x + 7].x
dp4 r3.x, r1, r2
lt r3.x, r3.x, l(0)
movc r3.x, r3.x, -v2.y, v2.y
mul r4.x, r3.x, cb0[r0.y + 4].y
mul r4.y, r3.x, cb0[r0.y + 5].y
mul r4.z, r3.x, cb0[r0.y + 6].y
mul r4.w, r3.x, cb0[r0.y + 7].y
mul r5.x, v2.x, cb0[r0.x + 4].y
mul r5.y, v2.x, cb0[r0.x + 5].y
mul r5.z, v2.x, cb0[r0.x + 6].y
mul r5.w, v2.x, cb0[r0.x + 7].y
add r4, r4, r5
mov r5.x, cb0[r0.z + 4].x
mov r5.y, cb0[r0.z + 5].x
mov r5.z, cb0[r0.z + 6].x
mov r5.w, cb0[r0.z + 7].x
dp4 r0.y, r5, r2
lt r0.y, r0.y, l(0)
movc r0.y, r0.y, -v2.z, v2.z
mul r6.x, r0.y, cb0[r0.z + 4].y
mul r6.y, r0.y, cb0[r0.z + 5].y
mul r6.z, r0.y, cb0[r0.z + 6].y
mul r6.w, r0.y, cb0[r0.z + 7].y
add r4, r4, r6
mov r6.x, cb0[r0.w + 4].x
mov r6.y, cb0[r0.w + 5].x
mov r6.z, cb0[r0.w + 6].x
mov r6.w, cb0[r0.w + 7].x
dp4 r0.z, r6, r2
lt r0.z, r0.z, l(0)
movc r0.z, r0.z, -v2.w, v2.w
mul r2.x, r0.z, cb0[r0.w + 4].y
mul r2.y, r0.z, cb0[r0.w + 5].y
mul r2.z, r0.z, cb0[r0.w + 6].y
mul r2.w, r0.z, cb0[r0.w + 7].y
add r2, r2, r4
mul r4.x, v2.x, cb0[r0.x + 4].x
mul r4.y, v2.x, cb0[r0.x + 5].x
mul r4.z, v2.x, cb0[r0.x + 6].x
mul r4.w, v2.x, cb0[r0.x + 7].x
mad r1, r1, r3.x, r4
mad r1, r5, r0.y, r1
mad r0, r6, r0.z, r1
dp4 r1.x, r0, r0
sqrt r1.x, r1.x
div r2, r2, r1.x
div r0, r0, r1.x
mul r1.xyz, r0.xyz, r2.www
mad r1.xyz, r0.www, r2.xyz, -r1.xyz
mul r3.xyz, r2.yzx, r0.zxy
mad r2.xyz, r0.yzx, r2.zxy, -r3.xyz
add r1.xyz, r1.xyz, r2.xyz
mul r2.xyz, r0.xyz, v0.zxy
mad r2.xyz, r0.zxy, v0.xyz, -r2.xyz
mad r2.xyz, r0.www, v0.yzx, r2.xyz
mul r3.xyz, r0.zxy, r2.xyz
mad r0.xyz, r0.yzx, r2.yzx, -r3.xyz
mad r0.xyz, r0.xyz, l(2, 2, 2, 0), v0.xyz
mad r0.xyz, r1.xyz, l(2, 2, 2, 0), r0.xyz
mov r0.w, l(1)
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
dp4 o0.w, r0, cb0[3]
ret
