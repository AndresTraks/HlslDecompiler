gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_siv v[3][0], position
dcl_input v[3][1].xyz
dcl_temps 1
dcl_inputprimitive triangle
dcl_stream m0
dcl_outputtopology linestrip
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_maxout 6
mov o0, v[0][0]
mov o1.xyz, v[0][1].xyz
emit_stream m0
mad r0.xyz, v[0][1].xyz, cb0[0].xxx, v[0][0].xyz
mov o0.xyz, r0.xyz
mov o0.w, v[0][0].w
mov o1.xyz, v[0][1].xyz
emit_stream m0
cut_stream m0
mov o0, v[1][0]
mov o1.xyz, v[1][1].xyz
emit_stream m0
mad r0.xyz, v[1][1].xyz, cb0[0].xxx, v[1][0].xyz
mov o0.xyz, r0.xyz
mov o0.w, v[1][0].w
mov o1.xyz, v[1][1].xyz
emit_stream m0
cut_stream m0
mov o0, v[2][0]
mov o1.xyz, v[2][1].xyz
emit_stream m0
mad r0.xyz, v[2][1].xyz, cb0[0].xxx, v[2][0].xyz
mov o0.xyz, r0.xyz
mov o0.w, v[2][0].w
mov o1.xyz, v[2][1].xyz
emit_stream m0
cut_stream m0
ret
