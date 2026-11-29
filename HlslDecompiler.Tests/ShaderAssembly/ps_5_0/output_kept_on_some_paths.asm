ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_buffer (float,float,float,float) u1
dcl_output o0.x
dcl_temps 1
if_nz cb0[0].x
store_uav_typed u1, l(0.000000, 0.000000, 0.000000, 0.000000), l(1, 1, 1, 1)
mov o0.x, l(1)
else
mov o0.x, l(0)
endif
ult r0.x, l(5), cb0[0].x
if_nz r0.x
store_uav_typed u1, l(0.000000, 0.000000, 0.000000, 0.000000), l(1, 1, 1, 1)
mov o0.x, l(4)
endif
ret
