ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured_opc u1, 12
dcl_uav_raw u2
dcl_input_ps_siv linear noperspective v0.xyz, position
dcl_input_ps linear v1
dcl_temps 3
imm_atomic_alloc r0.x, u1
ftou r0.yz, v0.yx
imad r0.y, r0.y, cb0[0].x, r0.z
ishl r0.y, r0.y, l(2)
imm_atomic_exch r1.y, u2, r0.y, r0.x
mul r2, v1.zyxw, l(255.001953, 255.001953, 255.001953, 255.001953)
ftoi r2, r2
ishl r0.yzw, r2.yzw, l(0, 8, 16, 24)
or r0.y, r0.y, r2.x
or r0.y, r0.z, r0.y
or r1.x, r0.w, r0.y
mov r1.z, v0.z
store_structured u1.xyz, r0.xxx, l(0), r1.xzy
ret
