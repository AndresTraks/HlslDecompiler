cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadID.x
dcl_temps 1
dcl_thread_group 64, 1, 1
mov r0.y, l(0)
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.z, vThreadID.x, l(0), t0.x
firstbit_hi r0.w, r0.z
iadd r0.w, -r0.w, l(31)
movc r0.x, r0.z, r0.w, l(0)
atomic_iadd u0, r0.xyxx, l(1)
utof r0.x, r0.x
mul r0.x, r0.x, l(0.03125)
countbits r0.y, r0.z
firstbit_lo r0.z, r0.z
bfrev r0.z, r0.z
utof r0.y, r0.y
f32tof16 r0.xy, r0.xy
imad r0.x, r0.y, l(65536), r0.x
xor r0.x, r0.z, r0.x
iadd r0.y, vThreadID.x, l(64)
store_structured u0.x, r0.y, l(0), r0.x
ret
