ps_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps
dcl_constantbuffer CB0[8], dynamicIndexed
dcl_uav_structured_opc u1, 12
dcl_input_ps linear v0.x
dcl_input_ps linear v0.y
dcl_input_ps constant v1.xy
dcl_input_ps constant v1.zw
dcl_input_ps constant v2.x
dcl_output o0
dcl_temps 2
imm_atomic_alloc r0.x, u1
store_structured u1.xy, r0.xx, l(0), v0.xy
mov r0, v1
dadd r0.xy, r0.zw, r0.xy
dtof r0.x, r0.xy
mov r1.x, v2.x
itof r0.y, cb0[r1.x].x
mov r0.zw, l(0, 0, 0, 1)
mov o0, r0
ret
