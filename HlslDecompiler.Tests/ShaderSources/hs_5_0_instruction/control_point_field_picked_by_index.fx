cbuffer C : register(b0)
{
	float Factor;
};

struct HS_IN
{
	float3 worldpos : WORLDPOS;
	float2 texcoord : TEXCOORD;
	float3 tangent : TANGENT;
};

struct HS_OUT
{
	float3 bezierpos : BEZIERPOS;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float3 tangent[4] : TANGENT;
	float2 texcoord[4] : TEXCOORD;
};

HS_CONST constants(InputPatch<HS_IN, 16> patch)
{
	HS_CONST o;

	int3 r0;
	r0.x = asint(0);
	o.edges[0] = Factor;
	r0.x = asint(1);
	o.edges[1] = Factor;
	r0.x = asint(2);
	o.edges[2] = Factor;
	r0.x = asint(3);
	o.edges[3] = Factor;
	r0.x = asint(0);
	o.inside[0] = Factor;
	r0.x = asint(1);
	o.inside[1] = Factor;
	r0.x = ((uint)0 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(0) & 3;
	r0.z = asint(0);
	o.tangent[0].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)1 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(1) & 3;
	r0.z = asint(1);
	o.tangent[1].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)2 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(2) & 3;
	r0.z = asint(2);
	o.tangent[2].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)3 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(3) & 3;
	r0.z = asint(3);
	o.tangent[3].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)4 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(4) & 3;
	r0.z = asint(4);
	o.texcoord[0].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)5 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(5) & 3;
	r0.z = asint(5);
	o.texcoord[1].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)6 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(6) & 3;
	r0.z = asint(6);
	o.texcoord[2].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)7 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(7) & 3;
	r0.z = asint(7);
	o.texcoord[3].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).x;
	r0.x = ((uint)0 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(0) & 3;
	r0.z = asint(0);
	o.tangent[0].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)1 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(1) & 3;
	r0.z = asint(1);
	o.tangent[1].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)2 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(2) & 3;
	r0.z = asint(2);
	o.tangent[2].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)3 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(3) & 3;
	r0.z = asint(3);
	o.tangent[3].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)4 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(4) & 3;
	r0.z = asint(4);
	o.texcoord[0].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)5 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(5) & 3;
	r0.z = asint(5);
	o.texcoord[1].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)6 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(6) & 3;
	r0.z = asint(6);
	o.texcoord[2].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = ((uint)7 < 4) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(7) & 3;
	r0.z = asint(7);
	o.texcoord[3].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent.xy).y;
	r0.x = asint(0);
	o.tangent[0].z = patch[r0.x].tangent.z;
	r0.x = asint(1);
	o.tangent[1].z = patch[r0.x].tangent.z;
	r0.x = asint(2);
	o.tangent[2].z = patch[r0.x].tangent.z;
	r0.x = asint(3);
	o.tangent[3].z = patch[r0.x].tangent.z;

	return o;
}

[domain("quad")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(16)]
[patchconstantfunc("constants")]
float3 main(InputPatch<HS_IN, 16> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID) : BEZIERPOS
{
	float3 o;

	float r0;
	r0 = sv_outputcontrolpointid;
	o = patch[r0.x].worldpos.xyz;

	return o;
}
