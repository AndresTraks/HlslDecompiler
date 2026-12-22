ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 2
dp3_sat r0.x, v1.xyz, cb0[0].xyz
mad r0, -r0.x, cb0[0].w, cb0[4]
dp3_sat r1.x, v1.xyz, cb0[1].xyz
mad r0, -r1.x, cb0[1].w, r0
dp3_sat r1.x, v1.xyz, cb0[2].xyz
mad r0, -r1.x, cb0[2].w, r0
dp3_sat r1.x, v1.xyz, cb0[3].xyz
mad o0, -r1.x, cb0[3].w, r0
ret
