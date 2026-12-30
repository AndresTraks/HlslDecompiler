ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[9], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v0.z
dcl_output o0.x
dcl_temps 1
sample_c_lz_aoffimmi_indexable(0,-1,0)(texture2d)(float,float,float,float) r0.x, v0.x, t0.x, s0, v0.z
mul r0.x, r0.x, cb0[1].x
sample_c_lz_aoffimmi_indexable(-1,-1,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[0].x, r0.x
sample_c_lz_aoffimmi_indexable(1,-1,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[2].x, r0.x
sample_c_lz_aoffimmi_indexable(-1,0,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[3].x, r0.x
sample_c_lz_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[4].x, r0.x
sample_c_lz_aoffimmi_indexable(1,0,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[5].x, r0.x
sample_c_lz_aoffimmi_indexable(-1,1,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[6].x, r0.x
sample_c_lz_aoffimmi_indexable(0,1,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad r0.x, r0.y, cb0[7].x, r0.x
sample_c_lz_aoffimmi_indexable(1,1,0)(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0, v0.z
mad o0.x, r0.y, cb0[8].x, r0.x
ret
