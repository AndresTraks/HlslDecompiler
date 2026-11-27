ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 2
sample_indexable(texture2d)(float,float,float,float) r0, v0.xyxx, t0, s0
mad r0, r0, l(2, 2, 2, 2), l(-1, -1, -1, -1)
dp4 r0.w, r0, r0
rsq r0.w, r0.w
mul r0.xyz, r0.www, r0.xyz
dp3 r0.w, v1.xyz, v1.xyz
rsq r0.w, r0.w
mul r1.xyz, r0.www, v1.xyz
dp3_sat o0, r0.xyz, r1.xyz
ret
