ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xyz
dcl_output o0.x
dcl_temps 2
mov r0.xyz, v0.xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
dp4 r1.y, r0, cb0[1]
dp4 r1.z, r0, cb0[3]
dp4 r0.x, r0, cb0[2]
div r0.x, r0.x, r1.z
div r0.yz, r1.xy, r1.zz
mad r0.yz, r0.yz, l(0, 0.5, -0.5, 0), l(0, 0.5, 0.5, 0)
add r0.x, r0.x, -cb0[4].x
sample_c_lz_aoffimmi_indexable(-1,-1,0)(texture2d)(float,float,float,float) r0.w, r0.y, t0.x, s0, r0.x
sample_c_lz_aoffimmi_indexable(0,-1,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
add r0.w, r0.w, r1.x
sample_c_lz_aoffimmi_indexable(1,-1,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
add r0.w, r0.w, r1.x
sample_c_lz_aoffimmi_indexable(-1,0,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
add r0.w, r0.w, r1.x
sample_c_lz_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
add r0.w, r0.w, r1.x
sample_c_lz_aoffimmi_indexable(1,0,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
add r0.w, r0.w, r1.x
sample_c_lz_aoffimmi_indexable(-1,1,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
add r0.w, r0.w, r1.x
sample_c_lz_aoffimmi_indexable(0,1,0)(texture2d)(float,float,float,float) r1.x, r0.y, t0.x, s0, r0.x
sample_c_lz_aoffimmi_indexable(1,1,0)(texture2d)(float,float,float,float) r0.x, r0.y, t0.x, s0, r0.x
add r0.y, r0.w, r1.x
add r0.x, r0.x, r0.y
mul o0.x, r0.x, l(0.111111112)
ret
