gs_5_0
dcl_globalFlags refactoringAllowed
dcl_input v[1][0].xy
dcl_input v[1][0].zw
dcl_input v[1][1].x
dcl_input v[1][1].y
dcl_input v[1][2].x
dcl_input v[1][2].y
dcl_temps 1
dcl_inputprimitive point
dcl_stream m0
dcl_outputtopology pointlist
dcl_output o0.xy
dcl_output o0.z
dcl_output o0.w
dcl_maxout 1
add r0.xy, v[0][0].zw, v[0][0].xy
mov o0.xy, r0.xy
mov o0.zw, v[0][2].xy
emit_stream m0
ret
