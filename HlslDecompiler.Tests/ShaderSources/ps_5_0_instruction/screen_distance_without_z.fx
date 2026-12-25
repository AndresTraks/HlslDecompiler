cbuffer C : register(b0)
{
	float4x4 viewProj;
	float2 screenSize;
	float pixelsPerEdge;
	float maxFactor;
};

struct PS_IN
{
	float3 a : A;
	float3 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float2 r2;
	r0.xyz = i.b.xyz;
	r0.w = 1;
	r1.x = dot(r0, transpose(viewProj)[0]);
	r1.y = dot(r0, transpose(viewProj)[1]);
	r0.x = dot(r0, transpose(viewProj)[3]);
	r0.xy = r1.xy / r0.xx;
	r0.xy = r0.xy * screenSize.xy;
	r0.xy = r0.xy * float2(0.5, 0.5);
	r1.xyz = i.a.xyz;
	r1.w = 1;
	r2.x = dot(r1, transpose(viewProj)[0]);
	r2.y = dot(r1, transpose(viewProj)[1]);
	r0.z = dot(r1, transpose(viewProj)[3]);
	r0.zw = r2.xy / r0.zz;
	r0.zw = r0.zw * screenSize.xy;
	r0.xy = r0.zw * float2(0.5, 0.5) + -(r0.xy);
	r0.x = dot(r0.xy, r0.xy);
	r0.x = sqrt(r0.x);
	r0.x = r0.x / pixelsPerEdge;
	r0.x = max(r0.x, 1);
	o = min(r0.x, maxFactor);

	return o;
}
