ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
sample_aoffimmi_indexable(0,-3,0)(texture2d)(float,float,float,float) r0, v0.xyxx, t0, s0
sample_aoffimmi_indexable(0,-2,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
add r0, r0, r1
sample_aoffimmi_indexable(0,-1,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
add r0, r0, r1
sample_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
add r0, r0, r1
sample_aoffimmi_indexable(0,1,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
add r0, r0, r1
sample_aoffimmi_indexable(0,2,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
add r0, r0, r1
sample_aoffimmi_indexable(0,3,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
add r0, r0, r1
sample_l_aoffimmi_indexable(-4,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(1)
sample_l_aoffimmi_indexable(-2,0,0)(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0, l(1)
add r1, r1, r2
sample_l_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0, l(1)
add r1, r1, r2
sample_l_aoffimmi_indexable(2,0,0)(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0, l(1)
add r1, r1, r2
sample_l_aoffimmi_indexable(4,0,0)(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0, l(1)
add r1, r1, r2
mul r1, r1, l(0.200000003, 0.200000003, 0.200000003, 0.200000003)
mad o0, r0, l(0.142857149, 0.142857149, 0.142857149, 0.142857149), r1
ret
