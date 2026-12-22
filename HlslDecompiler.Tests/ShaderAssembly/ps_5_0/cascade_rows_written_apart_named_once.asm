ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[17], dynamicIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2darray (float,float,float,float) t0
dcl_input_ps linear v0.xyz
dcl_input_ps linear v0.w
dcl_output o0.x
dcl_temps 4
lt r0, cb0[16], v0.w
and r0, r0, l(1065353216, 1065353216, 1065353216, 1065353216)
dp4 r0.x, r0, l(1, 1, 1, 1)
ftoi r0.x, r0.x
imin r0.x, r0.x, l(3)
itof r1.z, r0.x
ishl r0.x, r0.x, l(2)
mov r2.xyz, v0.xyz
mov r2.w, l(1)
dp4 r3.x, r2, cb0[r0.x]
dp4 r3.y, r2, cb0[r0.x + 1]
dp4 r0.x, r2, cb0[r0.x + 2]
mad r1.xy, r3.xy, l(0.5, -0.5, 0, 0), l(0.5, 0.5, 0, 0)
sample_c_lz_indexable(texture2darray)(float,float,float,float) o0.x, r1.x, t0.x, s0, r0.x
ret
