ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
sample_aoffimmi_indexable(-1,0,0)(texture2d)(float,float,float,float) r0, v0.xyxx, t0, s0
mul r0, r0, l(0.239999995, 0.239999995, 0.239999995, 0.239999995)
sample_aoffimmi_indexable(-2,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
mad r0, r1, l(0.0599999987, 0.0599999987, 0.0599999987, 0.0599999987), r0
sample_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
mad r0, r1, l(0.400000006, 0.400000006, 0.400000006, 0.400000006), r0
sample_aoffimmi_indexable(1,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
mad r0, r1, l(0.239999995, 0.239999995, 0.239999995, 0.239999995), r0
sample_aoffimmi_indexable(2,0,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0
mad o0, r1, l(0.0599999987, 0.0599999987, 0.0599999987, 0.0599999987), r0
ret
