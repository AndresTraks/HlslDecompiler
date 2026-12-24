cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_structured t2, 16
dcl_uav_typed_texture2d (float,float,float,float) u1
dcl_input vThreadID.xy
dcl_temps 2
dcl_thread_group 8, 8, 1
utof r0.xy, vThreadID.xy
add r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
mul r0.xy, r0.xy, l(0.00390625, 0.00390625, 0, 0)
sample_l r0, r0.xyxx, t0, s0, l(0)
mul r0, r0, cb0[0]
udiv null, r1.x, vThreadID.x, cb0[1].x
ld_structured r1, r1.x, l(0), t2
mul r0, r0, r1
store_uav_typed u1, vThreadID.xyyy, r0
ret
