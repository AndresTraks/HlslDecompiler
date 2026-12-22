cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
utof r0.x, vThreadID.x
add r0.x, r0.x, cb0[0].y
mov r0.y, l(0)
mov r0.z, cb0[0].x
loop
uge r0.w, r0.y, r0.z
breakc_nz r0.w
iadd r0.w, r0.z, r0.y
ushr r0.w, r0.w, l(1)
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.x, r0.w, l(0), t0.x
lt r1.x, r1.x, r0.x
iadd r1.y, r0.w, l(1)
movc r0.y, r1.x, r1.y, r0.y
movc r0.z, r1.x, r0.z, r0.w
endloop
store_structured u0.x, vThreadID.x, l(0), r0.y
ret
