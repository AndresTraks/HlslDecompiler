cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroupFlattened
dcl_temps 2
dcl_thread_group 64, 1, 1
and r0.x, vThreadIDInGroupFlattened.x, l(15)
ult r0.x, r0.x, l(12)
if_nz r0.x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.x, vThreadIDInGroupFlattened.x, l(0), t0.x
mov r0.y, l(4)
else
mov r0.xy, l(0, 0, 0, 0)
loop
uge r0.w, r0.y, l(16)
breakc_nz r0.w
iadd r0.w, r0.y, vThreadIDInGroupFlattened.x
iadd r0.w, r0.w, l(64)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r0.w, l(0), t0
imul null, r1.xy, r1.xy, r1.xy
iadd r0.w, r1.y, r1.x
imad r0.w, r1.z, r1.z, r0.w
imad r0.w, r1.w, r1.w, r0.w
iadd r0.x, r0.w, r0.x
iadd r0.y, r0.y, l(1)
endloop
mov r0.y, l(6)
endif
mov r0.z, l(0)
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r0.xyzz
ret
