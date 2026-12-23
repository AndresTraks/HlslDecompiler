cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
uge r0.x, vThreadID.x, cb0[0].x
if_nz r0.x
ret
endif
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(0), t0.x
mov r0.yz, l(0, -1, 0, 0)
loop
uge r0.w, r0.z, l(32)
breakc_nz r0.w
ushr r0.w, r0.x, r0.z
and r0.w, r0.w, l(15)
ishl r1.x, r0.z, l(2)
mov r1.y, r0.y
mov r1.z, l(0)
loop
uge r1.w, r1.z, l(4)
breakc_nz r1.w
iadd r1.w, r1.z, cb0[0].y
ieq r1.w, r0.w, r1.w
if_nz r1.w
iadd r1.w, r1.z, r1.x
mov r1.y, r1.w
break
endif
iadd r1.z, r1.z, l(1)
endloop
ine r0.w, r1.y, l(-1)
if_nz r0.w
mov r0.y, r1.y
break
endif
iadd r0.z, r0.z, l(1)
mov r0.y, r1.y
endloop
ieq r0.x, r0.y, l(-1)
if_nz r0.x
ret
endif
store_structured u0.x, vThreadID.x, l(0), r0.y
ret
