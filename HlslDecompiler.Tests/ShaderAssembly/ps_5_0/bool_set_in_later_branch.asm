ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_buffer (float,float,float,float) u1
dcl_output o0.x
dcl_temps 1
ieq r0.x, cb0[0].x, l(0)
if_z cb0[0].x
store_uav_typed u1, l(0.000000, 0.000000, 0.000000, 0.000000), l(1, 1, 1, 1)
mov r0.y, l(15)
else
mov r0.y, cb0[0].z
endif
if_nz cb0[0].y
store_uav_typed u1, l(0.000000, 0.000000, 0.000000, 0.000000), l(1, 1, 1, 1)
mov r0.x, l(-1)
endif
movc o0.x, r0.x, r0.y, l(2)
ret
