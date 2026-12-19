cbuffer Tess : register(b0)
{
	float3 cameraPos;
	float tessFactor;
};

struct HS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct HS_OUT
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct HS_CONST
{
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	int3 r0;
	r0.xy = 0 + int2(1, 2);
	r0.xy = (uint2)r0.xy % int2(3, 3);
	r0 = asint(patch[r0.y].position.xyz + patch[r0.x].position.xyz);
	r0 = asint(asfloat(r0.xyz) * float3(0.5, 0.5, 0.5) + -(cameraPos.xyz));
	r0.x = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.y = asint(tessFactor * 16);
	r0.x = asint(asfloat(r0.y) / asfloat(r0.x));
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), 64));
	r0.y = asint(0);
	o.edges[0] = asfloat(r0.x);
	r0.xy = 1 + int2(1, 2);
	r0.xy = (uint2)r0.xy % int2(3, 3);
	r0 = asint(patch[r0.y].position.xyz + patch[r0.x].position.xyz);
	r0 = asint(asfloat(r0.xyz) * float3(0.5, 0.5, 0.5) + -(cameraPos.xyz));
	r0.x = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.y = asint(tessFactor * 16);
	r0.x = asint(asfloat(r0.y) / asfloat(r0.x));
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), 64));
	r0.y = asint(1);
	o.edges[1] = asfloat(r0.x);
	r0.xy = 2 + int2(1, 2);
	r0.xy = (uint2)r0.xy % int2(3, 3);
	r0 = asint(patch[r0.y].position.xyz + patch[r0.x].position.xyz);
	r0 = asint(asfloat(r0.xyz) * float3(0.5, 0.5, 0.5) + -(cameraPos.xyz));
	r0.x = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.y = asint(tessFactor * 16);
	r0.x = asint(asfloat(r0.y) / asfloat(r0.x));
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), 64));
	r0.y = asint(2);
	o.edges[2] = asfloat(r0.x);
	r0.x = asint(o.edges[0].x + o.edges[1].x);
	r0.x = asint(asfloat(r0.x) + o.edges[2].x);
	o.inside = asfloat(r0.x) * 0.333333343;

	return o;
}

[domain("tri")]
[partitioning("fractional_odd")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.position = patch[sv_outputcontrolpointid].position;
	o.texcoord = patch[sv_outputcontrolpointid].texcoord;

	return o;
}
