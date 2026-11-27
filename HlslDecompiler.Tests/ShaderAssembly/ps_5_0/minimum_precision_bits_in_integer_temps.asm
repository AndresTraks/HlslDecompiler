ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.x
dcl_output o0.xy
dcl_temps 1
mad r0.x, |v0.x|, l(-0.0187292993), l(0.0742610022)
mad r0.x, r0.x, |v0.x|, l(-0.212114394)
mad r0.x, r0.x, |v0.x|, l(1.57072878)
add r0.y, -|v0.x|, l(1)
sqrt r0.y, r0.y
mul r0.z, r0.y, r0.x
mad r0.z, r0.z, l(-2), l(3.14159274)
lt r0.w, v0.x, -v0.x
and r0.z, r0.w, r0.z
mad o0.x, r0.x, r0.y, r0.z
mad r0.x, |cb0[0].x|, l(-0.0187292993), l(0.0742610022)
mad r0.x, r0.x, |cb0[0].x|, l(-0.212114394)
mad r0.x, r0.x, |cb0[0].x|, l(1.57072878)
add r0.y, -|cb0[0].x|, l(1)
sqrt r0.y, r0.y
mul r0.z, r0.y, r0.x
mad r0.z, r0.z, l(-2), l(3.14159274)
lt r0.w, cb0[0].x, -cb0[0].x
and r0.z, r0.w, r0.z
mad o0.y, r0.x, r0.y, r0.z
ret
