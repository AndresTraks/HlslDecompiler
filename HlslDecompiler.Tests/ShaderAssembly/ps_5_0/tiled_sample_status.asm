ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_sampler s1, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texturecube (float,float,float,float) t1
dcl_input_ps linear v0.xy
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 4
sample_cl_s_aoffimmi_indexable(1,-1,0)(texture2d)(float,float,float,float) r0, r1.x, v0.xyxx, t0, s0, cb0[0].x
check_access_fully_mapped r1.x, r1.x
not r1.x, r1.x
movc r0, r1.x, l(0, 0, 0, 0), r0
sample_l_s_indexable(texturecube)(float,float,float,float) r1, r2.x, v1.xyzx, t1, s0, cb0[0].y
add r0, r0, r1
check_access_fully_mapped r1.x, r2.x
utof r1.x, r1.x
add r0, r0, r1.x
sample_c_lz_s_indexable(texture2d)(float,float,float,float) r1.x, r2.x, v0.x, t0.x, s1, l(0.5)
add r0, r0, r1.x
check_access_fully_mapped r1.x, r2.x
movc r1.x, r1.x, l(2), l(1)
gather4_s_aoffimmi_indexable(2,0,0)(texture2d)(float,float,float,float) r2, r3.x, v0.xyxx, t0, s0.x
mad r0, r0, r1.x, r2
check_access_fully_mapped r1.x, r3.x
utof r1.x, r1.x
add o0, r0, r1.x
ret
