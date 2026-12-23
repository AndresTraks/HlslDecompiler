hs_5_0
hs_decls
dcl_input_control_point_count 4
dcl_output_control_point_count 4
dcl_tessellator_domain domain_quad
dcl_tessellator_partitioning partitioning_fractional_even
dcl_tessellator_output_primitive output_triangle_ccw
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
hs_control_point_phase
dcl_input vOutputControlPointID
dcl_input v[4][0].xyz
dcl_input v[4][1].xyz
dcl_output o0.xyz
dcl_output o1.xyz
dcl_temps 1
mov r0.x, vOutputControlPointID
mov o0.xyz, v[r0.x][0].xyz
dp3 r0.y, v[r0.x][1].xyz, v[r0.x][1].xyz
rsq r0.y, r0.y
mul o1.xyz, r0.yyy, v[r0.x][1].xyz
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 4
dcl_input vForkInstanceID
dcl_input vicp[4][0].xyz
dcl_output_siv o0.x, finalQuadUeq0EdgeTessFactor
dcl_output_siv o1.x, finalQuadVeq0EdgeTessFactor
dcl_output_siv o2.x, finalQuadUeq1EdgeTessFactor
dcl_output_siv o3.x, finalQuadVeq1EdgeTessFactor
dcl_temps 3
dcl_indexrange o0 4
ult r0.x, vForkInstanceID.x, l(1)
iadd r0.yz, vForkInstanceID.xx, l(0, -1, 2, 0)
movc r0.x, r0.x, l(0), r0.y
udiv null, r0.y, r0.z, l(3)
mov r1.xyz, vicp[r0.y + 1][0].xyz
mov r0.xyz, vicp[r0.x][0].xyz
mov r0.w, l(1)
dp4 r2.x, r0, cb0[0]
dp4 r2.y, r0, cb0[1]
dp4 r0.x, r0, cb0[3]
div r0.xy, r2.xy, r0.xx
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r0.z, r1, cb0[3]
div r0.zw, r2.xy, r0.zz
mul r0.zw, r0.zw, cb0[4].xy
mad r0.xy, r0.xy, cb0[4].xy, -r0.zw
dp2 r0.x, r0.xy, r0.xy
sqrt r0.x, r0.x
div r0.x, r0.x, cb0[4].z
max r0.x, r0.x, l(1)
min r0.x, r0.x, cb0[4].w
mov r0.y, vForkInstanceID.x
mov o[r0.y].x, r0.x
ret
hs_join_phase
dcl_hs_join_phase_instance_count 2
dcl_input vpc0.x
dcl_input vpc1.x
dcl_input vpc2.x
dcl_input vpc3.x
dcl_input vJoinInstanceID
dcl_output_siv o4.x, finalQuadUInsideTessFactor
dcl_output_siv o5.x, finalQuadVInsideTessFactor
dcl_temps 1
dcl_indexrange o4 2
dcl_indexrange vpc0 4
iadd r0.x, -vJoinInstanceID.x, l(1)
max r0.x, vpc[r0.x].x, vpc[r0.x + 2].x
mov r0.y, vJoinInstanceID.x
mov o[r0.y + 4].x, r0.x
ret
