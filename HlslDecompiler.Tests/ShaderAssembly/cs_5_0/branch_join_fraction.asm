cs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 1, 0, 0, 0 }, { 1.5, 0, 0, 0 }, { 2, 0, 0, 0 }, { 3, 0, 0, 0 }, { 4, 0, 0, 0 }, { 8, 0, 0, 0 }, { 12, 0, 0, 0 } }
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadID.xy
dcl_temps 2
dcl_thread_group 8, 8, 1
utof r0.xy, vThreadID.xy
add r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
mov r1.y, l(0)
mov r0.zw, l(0, 0, 0, 0)
loop
uge r1.z, r0.w, l(7)
breakc_nz r1.z
mul r1.x, cb0[0].x, icb[r0.w].x
mad r1.xz, r0.xy, cb0[0].xy, r1.xy
sample_l_indexable(texture2d)(float,float,float,float) r1.x, r1.x, t0.x, s0, l(0)
max r0.z, r0.z, r1.x
iadd r0.w, r0.w, l(1)
endloop
lt r0.x, l(0.00999999978), r0.z
if_nz r0.x
add r1.x, r0.z, r0.z
mad r1.y, -r0.z, l(2), l(1)
mov r1.z, l(0)
else
mov r1.xyz, l(0, 0, 0.25, 0)
endif
store_uav_typed u0, vThreadID.xyyy, r1.xyzx
ret
