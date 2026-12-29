vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[132], dynamicIndexed
dcl_input v0.xyz
dcl_input v1.xy
dcl_input v2.xy
dcl_output_siv o0, position
dcl_temps 4
ishl r0.xy, v1.xy, l(1, 1, 0, 0)
dp4 r0.z, cb0[r0.x + 4], cb0[r0.y + 4]
lt r0.z, r0.z, l(0)
movc r1, r0.z, -cb0[r0.y + 4], cb0[r0.y + 4]
mul r1, r1, v2.y
mad r1, cb0[r0.x + 4], v2.x, r1
dp4 r0.x, r1, r1
sqrt r0.x, r0.x
bfi r0.yw, l(0, 31, 0, 31), l(0, 1, 0, 1), v1.xy, l(0, 1, 0, 1)
movc r2, r0.z, -cb0[r0.w + 4], cb0[r0.w + 4]
mul r2, r2, v2.y
mad r2, cb0[r0.y + 4], v2.x, r2
div r2, r2, r0.x
div r0, r1, r0.x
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
