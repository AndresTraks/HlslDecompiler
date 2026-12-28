ps_5_1
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t3
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
sample r0, v0.xyxx, t0, s0
sample r1, v0.xyxx, t1, s0
add r0, r0, r1
sample r1, v0.xyxx, t2, s0
add r0, r0, r1
sample r1, v0.xyxx, t3, s0
add o0, r0, r1
ret
