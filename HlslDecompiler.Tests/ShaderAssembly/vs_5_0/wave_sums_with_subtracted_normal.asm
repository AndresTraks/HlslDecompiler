vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[8], immediateIndexed
dcl_input v0.xyz
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_temps 3
dp2 r0.x, cb0[5].xy, v0.xz
mad r0.x, r0.x, cb0[5].z, cb0[4].x
sincos r0.x, r1.x, r0.x
mad r0.x, r0.x, cb0[5].w, v0.y
mul r0.y, r1.x, cb0[5].w
mul r0.y, r0.y, cb0[5].z
dp2 r0.z, cb0[6].xy, v0.xz
mad r0.z, r0.z, cb0[6].z, cb0[4].x
sincos r1.x, r2.x, r0.z
mad r0.x, r1.x, cb0[6].w, r0.x
mul r0.z, r2.x, cb0[6].w
mul r0.z, r0.z, cb0[6].z
mul r0.zw, r0.zz, cb0[6].xy
mad r0.yz, -r0.yy, cb0[5].xy, -r0.zw
dp2 r0.w, cb0[7].xy, v0.xz
mad r0.w, r0.w, cb0[7].z, cb0[4].x
sincos r1.x, r2.x, r0.w
mad r1.y, r1.x, cb0[7].w, r0.x
mul r0.x, r2.x, cb0[7].w
mul r0.x, r0.x, cb0[7].z
mad r0.xz, -r0.xx, cb0[7].xy, r0.yz
mov r1.xz, v0.xz
mov r1.w, l(1)
dp4 o0.x, r1, cb0[0]
dp4 o0.y, r1, cb0[1]
dp4 o0.z, r1, cb0[2]
dp4 o0.w, r1, cb0[3]
mov r0.y, l(1)
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul o1.xyz, r0.www, r0.xyz
ret
