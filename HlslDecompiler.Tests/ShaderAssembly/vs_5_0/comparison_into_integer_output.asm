vs_5_0
dcl_globalFlags refactoringAllowed
dcl_input v0
dcl_input v1.xy
dcl_output_siv o0, position
dcl_output o1.xy
mov o0, v0
ine o1.xy, v1.xy, l(0, 0, 0, 0)
ret
