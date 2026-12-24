ps_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_constantbuffer CB1[1], immediateIndexed
dcl_constantbuffer CB4[2], dynamicIndexed
dcl_constantbuffer CB5[2], dynamicIndexed
dcl_constantbuffer CB6[2], dynamicIndexed
dcl_constantbuffer CB7[2], dynamicIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps constant v1.x
dcl_output o0
dcl_temps 1
dp3_sat r0.x, v0.xyz, cb1[0].xyz
mul r0.x, r0.x, cb1[0].w
mov r0.y, cb0[0].x
mov r0.z, v1.x
mad r0, cb[r0.y + 4][0], r0.x, cb[r0.z + 4][1].x
add o0, r0, cb6[1].y
ret
