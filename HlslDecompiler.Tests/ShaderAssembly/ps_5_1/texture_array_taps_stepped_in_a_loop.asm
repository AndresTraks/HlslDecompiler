ps_5_1
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t3
dcl_resource_texture2d (float,float,float,float) t4
dcl_resource_texture2d (float,float,float,float) t5
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
sample r0, v0.xyxx, t0, s0
add r1, v0.xyxy, l(0.00999999978, 0.00999999978, 0.0199999996, 0.0199999996)
sample r2, r1.xyxx, t1, s0
add r0, r0, r2
sample r1, r1.zwzz, t2, s0
add r0, r0, r1
add r1, v0.xyxy, l(0.0299999993, 0.0299999993, 0.0399999991, 0.0399999991)
sample r2, r1.xyxx, t3, s0
add r0, r0, r2
sample r1, r1.zwzz, t4, s0
add r0, r0, r1
add r1.xy, v0.xy, l(0.0499999970, 0.0499999970, 0, 0)
sample r1, r1.xyxx, t5, s0
add r0, r0, r1
mul o0, r0, l(0.166666672, 0.166666672, 0.166666672, 0.166666672)
ret
