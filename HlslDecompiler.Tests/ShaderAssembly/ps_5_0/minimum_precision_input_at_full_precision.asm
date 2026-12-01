ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_input_ps linear v0
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 2
add [precise] r0, v0, l(2, 2, 2, 2)
mul [precise] r0, r0, l(3, 3, 3, 3)
add [precise] r0, r0, l(2, 2, 2, 2)
dp2 [precise] r1.x, v1.xy, l(0.5, 0.25, 0, 0)
add [precise] r0, r0, r1.x
lt [precise] r1, v0, l(0, 0, 0, 0)
and [precise] r1, r1, l(0x3f800000, 0x3f800000, 0x3f800000, 0x3f800000)
add [precise] o0, r0, r1
ret
