ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_sampler s2, mode_default
dcl_sampler s3, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t5
dcl_resource_texture2d (float,float,float,float) t6
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
sample_indexable(texture2d)(float,float,float,float) r0.x, v0.x, t0.x, s0
sample_indexable(texture2d)(float,float,float,float) r1, v0.xyxx, t2, s2
sample_indexable(texture2d)(float,float,float,float) r0.y, v0.y, t5.x, s3
mad r0, r0.x, r1, r0.y
add r1.xy, v0.xy, v0.xy
sample_indexable(texture2d)(float,float,float,float) r1.x, r1.x, t6.x, s0
add o0, r0, -r1.x
ret
