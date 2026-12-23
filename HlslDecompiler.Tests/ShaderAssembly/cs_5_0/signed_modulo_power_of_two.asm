cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_buffer (sint,sint,sint,sint) t0
dcl_uav_typed_buffer (sint,sint,sint,sint) u0
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
ld_indexable(buffer)(sint,sint,sint,sint) r0.x, vThreadID.x, t0.x
xor r0.y, r0.x, cb0[0].x
and r0.y, r0.y, l(-2147483648)
imax r0.z, cb0[0].x, -cb0[0].x
imax r0.w, r0.x, -r0.x
udiv r0.z, null, r0.w, r0.z
ineg r1.x, r0.z
movc r0.y, r0.y, r1.x, r0.z
and r0.z, r0.x, l(-2147483648)
xor r0.x, r0.x, l(7)
and r0.x, r0.x, l(-2147483648)
and r1.x, r0.w, l(15)
udiv r0.w, null, r0.w, l(7)
ineg r1.y, r1.x
movc r0.z, r0.z, r1.y, r1.x
iadd r0.y, r0.z, r0.y
ineg r0.z, r0.w
movc r0.x, r0.x, r0.z, r0.w
iadd r0.x, r0.x, r0.y
store_uav_typed u0, vThreadID.x, r0.x
ret
