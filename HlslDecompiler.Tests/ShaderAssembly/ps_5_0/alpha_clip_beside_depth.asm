ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_input_ps linear v1.xy
dcl_output o0
dcl_output oDepth
dcl_temps 2
sample_indexable(texture2d)(float,float,float,float) r0, v1.xyxx, t1, s0
add r1.x, r0.w, -cb0[0].z
mov o0, r0
lt r0.x, r1.x, l(0)
discard_nz r0.x
sample_indexable(texture2d)(float,float,float,float) r0.x, v1.x, t0.x, s0
add r0.y, -cb0[0].x, cb0[0].y
mad r0.x, -r0.x, r0.y, cb0[0].y
mul r0.y, cb0[0].y, cb0[0].x
div r0.x, r0.y, r0.x
div oDepth, r0.x, cb0[0].y
ret
