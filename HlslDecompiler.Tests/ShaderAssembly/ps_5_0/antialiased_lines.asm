ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_input_ps linear v0.xy
dcl_input_ps linear v0.z
dcl_output o0
dcl_temps 2
deriv_rtx_coarse r0.xyz, v0.xyz
deriv_rty_coarse r1.xyz, v0.xyz
add r0.xyz, |r0.xyz|, |r1.xyz|
add r0.w, r0.z, r0.z
div r0.w, l(1, 1, 1, 1), r0.w
add r0.z, r0.z, v0.z
mul_sat r0.z, r0.w, r0.z
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mul o0.w, r0.z, cb0[1].w
add r0.zw, v0.xy, l(0, 0, -0.5, -0.5)
frc r0.zw, r0.zw
add r0.zw, r0.zw, l(0, 0, -0.5, -0.5)
div r0.xy, |r0.zw|, r0.xy
min r0.x, r0.y, r0.x
add_sat r0.x, r0.x, -cb0[0].x
add r0.x, -r0.x, l(1)
mul o0.xyz, r0.xxx, cb0[1].xyz
ret
