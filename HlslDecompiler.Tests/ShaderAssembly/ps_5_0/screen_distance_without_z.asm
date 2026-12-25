ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 3
mov r0.xyz, v1.xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
dp4 r1.y, r0, cb0[1]
dp4 r0.x, r0, cb0[3]
div r0.xy, r1.xy, r0.xx
mul r0.xy, r0.xy, cb0[4].xy
mul r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
mov r1.xyz, v0.xyz
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r0.z, r1, cb0[3]
div r0.zw, r2.xy, r0.zz
mul r0.zw, r0.zw, cb0[4].xy
mad r0.xy, r0.zw, l(0.5, 0.5, 0, 0), -r0.xy
dp2 r0.x, r0.xy, r0.xy
sqrt r0.x, r0.x
div r0.x, r0.x, cb0[4].z
max r0.x, r0.x, l(1)
min o0, r0.x, cb0[4].w
ret
