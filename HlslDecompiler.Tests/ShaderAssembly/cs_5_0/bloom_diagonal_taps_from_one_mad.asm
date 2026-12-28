cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadID.xy
dcl_temps 5
dcl_thread_group 8, 8, 1
utof r0.xy, vThreadID.xy
add r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
mul r0.xy, r0.xy, cb0[0].xy
mad r0.zw, r0.xy, l(0, 0, 2, 2), -cb0[0].xy
sample_l_indexable(texture2d)(float,float,float,float) r1.xyz, r0.zwz, t0.xyz, s0, l(0)
add r0.zw, r0.xy, r0.xy
mad r0.xy, r0.xy, l(2, 2, 0, 0), cb0[0].xy
sample_l_indexable(texture2d)(float,float,float,float) r2.xyz, r0.xyx, t0.xyz, s0, l(0)
mad r3, cb0[0].xyxy, l(1, -1, -1, 1), r0.zwzw
sample_l_indexable(texture2d)(float,float,float,float) r0.xyz, r0.zwz, t0.xyz, s0, l(0)
mul r0.xyz, r0.xyz, l(0.5, 0.5, 0.5, 0)
sample_l_indexable(texture2d)(float,float,float,float) r4.xyz, r3.xyx, t0.xyz, s0, l(0)
sample_l_indexable(texture2d)(float,float,float,float) r3.xyz, r3.zwz, t0.xyz, s0, l(0)
add r1.xyz, r1.xyz, r4.xyz
add r1.xyz, r3.xyz, r1.xyz
add r1.xyz, r2.xyz, r1.xyz
mad r0.xyz, r1.xyz, l(0.125, 0.125, 0.125, 0), r0.xyz
max r0.w, r0.y, r0.x
max r0.w, r0.z, r0.w
add r1.x, r0.w, -cb0[0].z
max r0.w, r0.w, l(0.0000999999975)
max r1.x, r1.x, l(0)
div r0.w, r1.x, r0.w
mul r0.xyz, r0.www, r0.xyz
mov r0.w, l(1)
store_uav_typed u0, vThreadID.xyyy, r0
ret
