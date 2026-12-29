ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 3
mov r0.yz, l(0, 0, 0, 0)
sample_indexable(texture2d)(float,float,float,float) r0.w, v0.x, t0.x, s0
mul r0.x, r0.w, cb0[0].x
add r0.yzw, r0.xyz, v1.yzx
deriv_rty_fine r1.xyz, r0.zwy
deriv_rtx_fine r0.yzw, r0.yzw
mul r2.xyz, r0.yzw, r1.xyz
mad r0.yzw, r1.zxy, r0.zwy, -r2.xyz
dp3 r1.x, r0.yzw, r0.yzw
rsq r1.x, r1.x
mul r0.yzw, r0.yzw, r1.xxx
mad o0.xyz, r0.yzw, l(0.5, 0.5, 0.5, 0), l(0.5, 0.5, 0.5, 0)
deriv_rtx_coarse r0.y, r0.x
deriv_rty_coarse r0.x, r0.x
add o0.w, |r0.x|, |r0.y|
ret
