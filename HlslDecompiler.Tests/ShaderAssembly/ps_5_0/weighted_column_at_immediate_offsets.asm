ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[7], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
sample_l_aoffimmi_indexable(0,-2,0)(texture2d)(float,float,float,float) r0, v0.xyxx, t0, s0, l(0)
mul r0, r0, cb0[1].x
sample_l_aoffimmi_indexable(0,-3,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(0)
mad r0, r1, cb0[0].x, r0
sample_l_aoffimmi_indexable(0,-1,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(0)
mad r0, r1, cb0[2].x, r0
sample_l_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(0)
mad r0, r1, cb0[3].x, r0
sample_l_aoffimmi_indexable(0,1,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(0)
mad r0, r1, cb0[4].x, r0
sample_l_aoffimmi_indexable(0,2,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(0)
mad r0, r1, cb0[5].x, r0
sample_l_aoffimmi_indexable(0,3,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0, l(0)
mad o0, r1, cb0[6].x, r0
ret
