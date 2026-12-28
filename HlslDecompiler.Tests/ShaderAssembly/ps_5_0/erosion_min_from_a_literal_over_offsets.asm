ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[6], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
add r0.xy, v0.xy, cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r0, r0.xyxx, t0, s0
min r0, r0, l(1000000000, 1000000000, 1000000000, 1000000000)
add r1.xy, v0.xy, cb0[1].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
min r0, r0, r1
add r1.xy, v0.xy, cb0[2].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
min r0, r0, r1
add r1.xy, v0.xy, cb0[3].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
min r0, r0, r1
add r1.xy, v0.xy, cb0[4].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
min r0, r0, r1
add r1.xy, v0.xy, cb0[5].xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
min o0, r0, r1
ret
