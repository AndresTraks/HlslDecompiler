ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_buffer (float,float,float,float) u1
dcl_output o0.x
dcl_temps 2
mov r0.xy, l(0, 0, 0, 0)
loop
uge r0.z, r0.y, l(4)
breakc_nz r0.z
ieq r1.yz, r0.yy, cb0[0].xy
if_nz r1.y
store_uav_typed u1, l(0.000000, 0.000000, 0.000000, 0.000000), l(1, 1, 1, 1)
mov r1.x, l(15)
endif
if_nz r1.z
store_uav_typed u1, l(0.000000, 0.000000, 0.000000, 0.000000), l(1, 1, 1, 1)
mov r1.xy, l(30, NaN, 0, 0)
endif
movc r0.z, r1.y, r1.x, l(2)
add r0.x, r0.z, r0.x
iadd r0.y, r0.y, l(1)
endloop
mov o0.x, r0.x
ret
