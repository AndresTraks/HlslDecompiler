ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.xyw
dcl_input_ps linear v1.xy
dcl_input_ps linear v2.xy
dcl_output o0
dcl_temps 2
mul r0, v0.xyxy, cb0[0].xyxy
div r0, r0, v0.w
mov r1.xy, v1.xy
mov r1.zw, v2.xy
add r0, -r0, r1
mul r1.x, r0.w, r0.x
mad o0.x, r0.y, r0.z, -r1.x
dp2 r0.x, r0.xy, r0.xy
dp2 r0.y, r0.zw, r0.zw
sqrt o0.yz, r0.xy
mov o0.w, l(1)
ret
