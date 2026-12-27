gs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_siv v[3][0], position
dcl_temps 2
dcl_inputprimitive triangle
dcl_stream m0
dcl_outputtopology trianglestrip
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_maxout 3
mov o0, v[0][0]
div r0.xy, v[1][0].xy, v[1][0].ww
mul r0.zw, r0.xy, cb0[0].xy
div r1.xy, v[2][0].xy, v[2][0].ww
mad r0.zw, r1.xy, cb0[0].xy, -r0.zw
dp2 r0.z, r0.zw, r0.zw
div r1.zw, v[0][0].xy, v[0][0].ww
mul r1.zw, r1.zw, cb0[0].xy
mad r1.xy, r1.xy, cb0[0].xy, -r1.zw
mad r0.xy, r0.xy, cb0[0].xy, -r1.zw
mul r0.w, r0.x, r1.y
mad r0.w, r1.x, r0.y, -r0.w
dp2 r1.x, r1.xy, r1.xy
sqrt r1.x, r1.x
div r1.x, |r0.w|, r1.x
dp2 r0.x, r0.xy, r0.xy
sqrt r0.xz, r0.xz
div r0.xy, |r0.ww|, r0.xz
mov o1.x, r0.y
mov o1.yz, l(0, 0, 0, 0)
emit_stream m0
mov o0, v[1][0]
mov o1.xz, l(0, 0, 0, 0)
mov o1.y, r1.x
emit_stream m0
mov o0, v[2][0]
mov o1.xy, l(0, 0, 0, 0)
mov o1.z, r0.x
emit_stream m0
ret
