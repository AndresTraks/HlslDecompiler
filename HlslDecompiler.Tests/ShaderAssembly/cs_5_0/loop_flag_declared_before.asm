cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(0), t0.x
if_z cb0[0].x
ftou r0.y, r0.x
iadd r0.y, r0.y, l(1)
else
ftoi r0.x, r0.x
iadd r0.x, r0.x, l(-1)
uge r0.z, l(255), r0.x
movc r0.z, r0.z, l(128), l(32768)
mov r1.y, l(0)
mov r1.z, l(0)
mov r1.w, r0.z
mov r0.w, l(0)
mov r2.x, l(0)
loop
ige r2.y, r0.w, l(8)
mov r2.x, l(0)
breakc_nz r2.y
and r2.y, r0.x, r1.w
ine r2.z, r2.y, l(0)
if_nz r2.y
mov r1.z, l(-1)
mov r2.x, l(-1)
break
endif
ishr r1.x, r1.w, l(1)
iadd r0.w, r0.w, l(1)
mov r1.zw, r1.yx
mov r2.x, r2.z
endloop
and r0.z, r1.z, r2.x
and r0.x, r0.x, r0.z
bfi r0.y, l(31), l(1), r0.x, l(1)
endif
store_structured u0.x, vThreadID.x, l(0), r0.y
ret
