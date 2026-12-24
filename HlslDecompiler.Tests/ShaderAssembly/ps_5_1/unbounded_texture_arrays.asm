ps_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t65536
dcl_resource_texture2d (float,float,float,float) t65537
dcl_resource_texture2d (float,float,float,float) t65538
dcl_resource_texture2d (float,float,float,float) t65539
dcl_resource_texture2d (float,float,float,float) t131072
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
mov r0.x, cb0[0].x
sample r0, v0.xyxx, t[r0.x + 65536], s0
sample r1, v0.xyxx, t0, s0
mul r2.xy, v0.xy, l(0.5, 0.5, 0, 0)
sample r2, r2.xyxx, t65539, s0
mad r0, r0, r1, r2
mov r1.x, cb0[0].y
sample r1.x, v0.x, t[r1.x + 131072].x, s0
mul o0, r0, r1.x
ret
