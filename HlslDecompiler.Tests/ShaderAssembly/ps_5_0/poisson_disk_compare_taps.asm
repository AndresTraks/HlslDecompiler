ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 2
mad r0, cb0[0].x, l(-0.939999998, -0.400000006, 0.939999998, -0.769999981), v1.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, v1.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, r0.w, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
mad r1, cb0[0].x, l(-0.0900000036, -0.930000007, 0.340000004, 0.289999992), v1.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, r1.y, t0.x, s0, v1.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
add r0.x, r0.z, r0.x
mad r1, cb0[0].x, l(-0.910000026, 0.460000008, -0.810000002, -0.879999995), v1.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, r1.y, t0.x, s0, v1.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
add r0.x, r0.z, r0.x
mad r1, cb0[0].x, l(-0.379999995, 0.280000001, 0.970000029, 0.75), v1.xyxy
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.y, r1.y, t0.x, s0, v1.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.x, s0, v1.z
add r0.x, r0.y, r0.x
add r0.x, r0.z, r0.x
mul o0, r0.x, l(0.125, 0.125, 0.125, 0.125)
ret
