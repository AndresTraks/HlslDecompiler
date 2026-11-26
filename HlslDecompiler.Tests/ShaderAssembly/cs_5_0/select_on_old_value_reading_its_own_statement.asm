cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 1, 1, 1
switch cb0[0].x
case l(1)
mov r0.x, l(1)
break
default
mov r0.x, l(0)
break
endswitch
utof r0.y, vThreadID.x
mul r1, r0.y, cb0[1]
round_pi r1, r1
ilt r0.y, cb0[0].x, l(2)
ftou r2, r1
and r2, r2, l(1, 1, 1, 1)
movc r2, r0.y, r2, r0.x
ieq r0.x, r0.x, l(1)
or r0.x, r0.y, r0.x
eq r3, r1, l(1, 1, 1, 1)
and r0.yz, r3.zw, r3.xy
and r0.y, r0.z, r0.y
and r0.x, r0.y, r0.x
if_z r0.x
ieq r3, r2, l(1, 1, 1, 1)
and r3, r3, l(1, 1, 1, 1)
mul r1, r1, l(0.5, 0.5, 0.5, 0.5)
ftoi r1, r1
iadd r1, r1, r3
store_structured u0, vThreadID.x, l(0), r1
endif
iadd r0.y, vThreadID.x, l(1)
iadd r1, r0.x, r2
store_structured u0, r0.y, l(0), r1
ret
