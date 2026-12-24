ps_5_1
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_sampler s1, mode_default
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t4
dcl_input_ps linear v0.xy
dcl_input_ps constant v1.xy
dcl_output o0
dcl_temps 2
mov r0.xy, v1.xy
sample r0, v0.xyxx, t[r0.x + 4], s[r0.y + 0]
sample r1, v0.xyxx, t2, s0
add r0, r0, r1
sample r1, v0.xyxx, t4, s1
add o0, r0, r1
ret
