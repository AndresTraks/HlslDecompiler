cbuffer C : register(b0)
{
	float4x4 viewProj;
	float pixelsPerEdge;
	float maxFactor;
};

struct HS_IN
{
	float3 position : POSITION;
};

struct HS_OUT
{
	float3 position : POSITION;
};

struct HS_CONST
{
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	int4 r0;
	float4 r1;
	float3 r2;
	r0.xy = 0 + int2(1, 2);
	r0.xy = (uint2)r0.xy % int2(3, 3);
	r1.xyz = patch[r0.x].position.xyz;
	r0.xyz = asint(patch[r0.y].position.xyz);
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r2.z = dot(r1, transpose(viewProj)[2]);
	r1.x = dot(r1, transpose(viewProj)[3]);
	r1.xyz = r2.xyz / r1.xxx;
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r2.z = dot(asfloat(r0), transpose(viewProj)[2]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xyz = asint(r2.xyz / asfloat(r0.xxx));
	r0.xyz = asint(-(asfloat(r0.xyz)) + r1.xyz);
	r0.x = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) * pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
	r0.y = asint(0);
	o.edges[0] = asfloat(r0.x);
	r0.xy = 1 + int2(1, 2);
	r0.xy = (uint2)r0.xy % int2(3, 3);
	r1.xyz = patch[r0.x].position.xyz;
	r0.xyz = asint(patch[r0.y].position.xyz);
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r2.z = dot(r1, transpose(viewProj)[2]);
	r1.x = dot(r1, transpose(viewProj)[3]);
	r1.xyz = r2.xyz / r1.xxx;
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r2.z = dot(asfloat(r0), transpose(viewProj)[2]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xyz = asint(r2.xyz / asfloat(r0.xxx));
	r0.xyz = asint(-(asfloat(r0.xyz)) + r1.xyz);
	r0.x = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) * pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
	r0.y = asint(1);
	o.edges[1] = asfloat(r0.x);
	r0.xy = 2 + int2(1, 2);
	r0.xy = (uint2)r0.xy % int2(3, 3);
	r1.xyz = patch[r0.x].position.xyz;
	r0.xyz = asint(patch[r0.y].position.xyz);
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r2.z = dot(r1, transpose(viewProj)[2]);
	r1.x = dot(r1, transpose(viewProj)[3]);
	r1.xyz = r2.xyz / r1.xxx;
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r2.z = dot(asfloat(r0), transpose(viewProj)[2]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xyz = asint(r2.xyz / asfloat(r0.xxx));
	r0.xyz = asint(-(asfloat(r0.xyz)) + r1.xyz);
	r0.x = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) * pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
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

	return o;
}
