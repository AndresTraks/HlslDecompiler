cbuffer cb : register(b0)
{
	float4x4 world;
	float tessScale;
};

struct HS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_OUT
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_CONST
{
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	float r0;
	r0 = 0;
	o.edges[0] = tessScale;
	r0 = 1;
	o.edges[1] = tessScale;
	r0 = 2;
	o.edges[2] = tessScale;
	o.inside = tessScale;

	return o;
}

[domain("tri")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	float4 r0;
	float r1;
	r0.w = 1;
	r1 = sv_outputcontrolpointid;
	r0.xyz = patch[r1.x].position.xyz;
	o.position.x = dot(r0, transpose(world)[0]);
	o.position.y = dot(r0, transpose(world)[1]);
	o.position.z = dot(r0, transpose(world)[2]);
	r0.xyz = patch[1].normal.xyz + patch[0].normal.xyz;
	r0.xyz = r0.xyz + patch[2].normal.xyz;
	r0.xyz = r0.xyz * float3(0.333333343, 0.333333343, 0.333333343) + -(patch[r1.x].normal.xyz);
	r0.xyz = r0.xyz * float3(0.25, 0.25, 0.25) + patch[r1.x].normal.xyz;
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	o.normal = r0.www * r0.xyz;

	return o;
}
