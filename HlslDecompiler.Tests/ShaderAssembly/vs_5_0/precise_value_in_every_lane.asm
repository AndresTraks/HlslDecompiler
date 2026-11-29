vs_5_0
dcl_globalFlags refactoringAllowed
dcl_input v0
dcl_output_siv o0, position
dcl_output o1
dcl_temps 2
mul [precise] r0, v0, l(2, 2, 2, 2)
mul [precise] r1, v0, v0
dp4 [precise] r0.x, r1, r0
mul [precise] o0, r0.x, r0.x
mov [precise] o1, r0.x
ret
