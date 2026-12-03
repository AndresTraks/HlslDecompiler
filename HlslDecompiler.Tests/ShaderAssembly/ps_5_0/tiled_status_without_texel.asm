ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_structured t1, 8
dcl_input_ps linear v0.xy
dcl_input_ps constant v1.x
dcl_output o0
dcl_temps 1
sample_cl_s_indexable(texture2d)(float,float,float,float) null, r0.x, v0.xyxx, t0, s0, l(0.5)
check_access_fully_mapped r0.x, r0.x
movc o0.x, r0.x, l(1), l(0)
ld_structured_s_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) null, r0.x, v1.x, l(0), t1.xyxx
check_access_fully_mapped r0.x, r0.x
utof o0.y, r0.x
mov o0.zw, l(0, 0, 0, 1)
ret
