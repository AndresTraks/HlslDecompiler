ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0
dcl_input_ps linear v1
dcl_output o0
dcl_temps 2
add r0, v0, -v1
dp2 r1.x, r0.xy, r0.xy
dp2 r1.z, r0.zw, r0.zw
sqrt r1.xy, r1.xz
div o0.xy, cb0[0].xx, r1.xy
mov o0.w, l(1)
mul r0.x, r0.w, r0.x
mad o0.z, r0.y, r0.z, -r0.x
ret
