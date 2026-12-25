ps_5_0
dcl_globalFlags refactoringAllowed
dcl_input_ps linear v0
dcl_output o0
sincos o0.x, null, -v0.x
sincos o0.y, null, |v0.y|
sincos null, o0.z, -|v0.z|
sincos null, o0.w, v0.w
ret
