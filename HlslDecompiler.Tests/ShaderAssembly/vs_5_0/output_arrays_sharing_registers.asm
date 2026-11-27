vs_5_0
dcl_globalFlags refactoringAllowed
dcl_input v0
dcl_input v1
dcl_input v2
dcl_output_siv o0, position
dcl_output o1.xy
dcl_output o1.zw
dcl_output o2.xy
dcl_output o2.zw
mov o0, v0
mov o1.xz, v1.xz
mad o1.yw, v2.xz, l(0, 2, 0, 1), l(0, 0, 0, 1)
mov o2.xz, v1.yw
mad o2.yw, v2.yw, l(0, 2, 0, 1), l(0, 0, 0, 1)
ret
