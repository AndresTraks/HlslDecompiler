cbuffer C : register(b0)
{
	float4x4 viewProj;
	float2 screen;
	float pixelsPerEdge;
	float maxFactor;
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
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch)
{
	HS_CONST o;

	int4 r0;
	float4 r1;
	float2 r2;
	r0.x = ((uint)0 < 1) ? -1 : 0;
	r0.yz = 0 + int2(-1, 2);
	r0.x = (r0.x != 0) ? 0 : r0.y;
	r0.y = (uint)r0.z % 3;
	r1.xyz = patch[r0.y + 1].position.xyz;
	r0.xyz = asint(patch[r0.x].position.xyz);
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xy = asint(r2.xy / asfloat(r0.xx));
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r0.z = asint(dot(r1, transpose(viewProj)[3]));
	r0.zw = asint(r2.xy / asfloat(r0.zz));
	r0.zw = asint(asfloat(r0.zw) * screen.xy);
	r0.xy = asint(asfloat(r0.xy) * screen.xy + -(asfloat(r0.zw)));
	r0.x = asint(dot(asfloat(r0.xy), asfloat(r0.xy)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) / pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
	r0.y = asint(0);
	o.edges[0] = asfloat(r0.x);
	r0.x = ((uint)1 < 1) ? -1 : 0;
	r0.yz = 1 + int2(-1, 2);
	r0.x = (r0.x != 0) ? 0 : r0.y;
	r0.y = (uint)r0.z % 3;
	r1.xyz = patch[r0.y + 1].position.xyz;
	r0.xyz = asint(patch[r0.x].position.xyz);
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xy = asint(r2.xy / asfloat(r0.xx));
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r0.z = asint(dot(r1, transpose(viewProj)[3]));
	r0.zw = asint(r2.xy / asfloat(r0.zz));
	r0.zw = asint(asfloat(r0.zw) * screen.xy);
	r0.xy = asint(asfloat(r0.xy) * screen.xy + -(asfloat(r0.zw)));
	r0.x = asint(dot(asfloat(r0.xy), asfloat(r0.xy)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) / pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
	r0.y = asint(1);
	o.edges[1] = asfloat(r0.x);
	r0.x = ((uint)2 < 1) ? -1 : 0;
	r0.yz = 2 + int2(-1, 2);
	r0.x = (r0.x != 0) ? 0 : r0.y;
	r0.y = (uint)r0.z % 3;
	r1.xyz = patch[r0.y + 1].position.xyz;
	r0.xyz = asint(patch[r0.x].position.xyz);
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xy = asint(r2.xy / asfloat(r0.xx));
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r0.z = asint(dot(r1, transpose(viewProj)[3]));
	r0.zw = asint(r2.xy / asfloat(r0.zz));
	r0.zw = asint(asfloat(r0.zw) * screen.xy);
	r0.xy = asint(asfloat(r0.xy) * screen.xy + -(asfloat(r0.zw)));
	r0.x = asint(dot(asfloat(r0.xy), asfloat(r0.xy)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) / pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
	r0.y = asint(2);
	o.edges[2] = asfloat(r0.x);
	r0.x = ((uint)3 < 1) ? -1 : 0;
	r0.yz = 3 + int2(-1, 2);
	r0.x = (r0.x != 0) ? 0 : r0.y;
	r0.y = (uint)r0.z % 3;
	r1.xyz = patch[r0.y + 1].position.xyz;
	r0.xyz = asint(patch[r0.x].position.xyz);
	r0.w = 1065353216;
	r2.x = dot(asfloat(r0), transpose(viewProj)[0]);
	r2.y = dot(asfloat(r0), transpose(viewProj)[1]);
	r0.x = asint(dot(asfloat(r0), transpose(viewProj)[3]));
	r0.xy = asint(r2.xy / asfloat(r0.xx));
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r0.z = asint(dot(r1, transpose(viewProj)[3]));
	r0.zw = asint(r2.xy / asfloat(r0.zz));
	r0.zw = asint(asfloat(r0.zw) * screen.xy);
	r0.xy = asint(asfloat(r0.xy) * screen.xy + -(asfloat(r0.zw)));
	r0.x = asint(dot(asfloat(r0.xy), asfloat(r0.xy)));
	r0.x = asint(sqrt(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) / pixelsPerEdge);
	r0.x = asint(max(asfloat(r0.x), 1));
	r0.x = asint(min(asfloat(r0.x), maxFactor));
	r0.y = asint(3);
	o.edges[3] = asfloat(r0.x);
	r0.x = -(0) + 1;
	r0.x = asint(max(o.edges[1].x, o.edges[3].x));
	r0.y = asint(0);
	o.inside[0] = asfloat(r0.x);
	r0.x = -(1) + 1;
	r0.x = asint(max(o.edges[0].x, o.edges[2].x));
	r0.y = asint(1);
	o.inside[1] = asfloat(r0.x);

	return o;
}

[domain("quad")]
[partitioning("fractional_even")]
[outputtopology("triangle_ccw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	float2 r0;
	r0.x = sv_outputcontrolpointid;
	o.position = patch[r0.x].position.xyz;
	r0.y = dot(patch[r0.x].normal.xyz, patch[r0.x].normal.xyz);
	r0.y = rsqrt(r0.y);
	o.normal = r0.yyy * patch[r0.x].normal.xyz;

	return o;
}
