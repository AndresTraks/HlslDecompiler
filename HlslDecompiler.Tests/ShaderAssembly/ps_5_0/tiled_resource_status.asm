ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texturecube (float,float,float,float) t1
dcl_resource_buffer (float,float,float,float) t2
dcl_input_ps linear v0.xy
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 3
sample_cl_s_aoffimmi_indexable(1,-2,0)(texture2d)(float,float,float,float) r0, r1.x, v0.xyxx, t0, s0, l(0.5)
check_access_fully_mapped r1.x, r1.x
movc r1.x, r1.x, l(1), l(0)
sample_l_aoffimmi_indexable(0,0,0)(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0, l(2)
mad r0, r0, r1.x, r2
sample_cl_s_indexable(texturecube)(float,float,float,float) r1, null, v1.xyzx, t1, s0, l(1.5)
add r0, r0, r1
gather4_aoffimmi_indexable(0,1,0)(texture2d)(float,float,float,float) r1, v0.xyxx, t0, s0.x
add r0, r0, r1
ld_s_indexable(buffer)(float,float,float,float) r1, r2.x, l(3, 3, 3, 3), t2
add r0, r0, r1
check_access_fully_mapped r1.x, r2.x
utof r1.x, r1.x
add o0, r0, r1.x
ret
