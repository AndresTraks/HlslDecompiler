ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (sint,sint,sint,sint) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 1
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(sint,sint,sint,sint) r0.x, r0.x, t0.x
firstbit_shi r0.x, r0.x
iadd r0.y, -r0.x, l(31)
ieq r0.x, r0.x, l(-1)
utof r0.y, r0.y
movc r0.x, r0.x, l(4294967296.0), r0.y
mul o0.xy, r0.xx, l(0.03125, 3, 0, 0)
mov o0.zw, l(0, 0, 0, 1)
ret
