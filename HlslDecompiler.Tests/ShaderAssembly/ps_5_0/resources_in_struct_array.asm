ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s1, mode_default
dcl_sampler s2, mode_default
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t3
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
sample_indexable(texture2d)(float,float,float,float) r0, v0.xyxx, t2, s1
sample_indexable(texture2d)(float,float,float,float) r1, v0.xyxx, t3, s2
add o0, r0, r1
ret
