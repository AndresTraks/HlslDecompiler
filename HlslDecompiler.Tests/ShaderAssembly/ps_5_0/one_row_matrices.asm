ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input_ps linear v0
dcl_output o0
dcl_temps 1
mul r0.xy, v0.yy, cb0[0].xy
dp2 o0.w, r0.xy, v0.zw
mul o0.x, v0.x, cb0[1].x
mul o0.y, v0.x, cb0[2].x
mul o0.z, v0.x, cb0[3].x
ret
