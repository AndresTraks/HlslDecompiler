cbuffer Params : register(b0)
{
	float factor;
};

struct HS_IN
{
	float3 position : POSITION;
	float3 texcoord : TEXCOORD;
	float3 tangent : TANGENT;
};

struct HS_OUT
{
	float3 position : POSITION;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float3 cornertangent[2] : CORNERTANGENT;
	float3 corneruv[2] : CORNERUV;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch)
{
	HS_CONST o;

	int3 r0;
	r0.x = asint(0);
	o.edges[0] = factor;
	r0.x = asint(1);
	o.edges[1] = factor;
	r0.x = asint(2);
	o.edges[2] = factor;
	r0.x = asint(3);
	o.edges[3] = factor;
	r0.x = asint(0);
	o.inside[0] = factor;
	r0.x = asint(1);
	o.inside[1] = factor;
	r0.x = ((uint)0 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(0) & 1;
	r0.z = asint(0);
	o.cornertangent[0].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).x;
	r0.x = ((uint)1 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(1) & 1;
	r0.z = asint(1);
	o.cornertangent[1].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).x;
	r0.x = ((uint)2 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(2) & 1;
	r0.z = asint(2);
	o.corneruv[0].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).x;
	r0.x = ((uint)3 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(3) & 1;
	r0.z = asint(3);
	o.corneruv[1].x = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).x;
	r0.x = ((uint)0 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(0) & 1;
	r0.z = asint(0);
	o.cornertangent[0].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).y;
	r0.x = ((uint)1 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(1) & 1;
	r0.z = asint(1);
	o.cornertangent[1].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).y;
	r0.x = ((uint)2 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(2) & 1;
	r0.z = asint(2);
	o.corneruv[0].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).y;
	r0.x = ((uint)3 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(3) & 1;
	r0.z = asint(3);
	o.corneruv[1].y = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).y;
	r0.x = ((uint)0 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(0) & 1;
	r0.z = asint(0);
	o.cornertangent[0].z = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).z;
	r0.x = ((uint)1 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(1) & 1;
	r0.z = asint(1);
	o.cornertangent[1].z = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).z;
	r0.x = ((uint)2 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(2) & 1;
	r0.z = asint(2);
	o.corneruv[0].z = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).z;
	r0.x = ((uint)3 < 2) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.y = asint(3) & 1;
	r0.z = asint(3);
	o.corneruv[1].z = (r0.x == 0 ? patch[r0.y].texcoord : patch[r0.y].tangent).z;

	return o;
}

[domain("quad")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
float3 main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID) : POSITION
{
	float3 o;

	float r0;
	r0 = sv_outputcontrolpointid;
	o = patch[r0.x].position.xyz + patch[r0.x].position.xyz;

	return o;
}
