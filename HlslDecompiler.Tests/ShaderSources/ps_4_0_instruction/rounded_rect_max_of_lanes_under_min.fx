cbuffer C : register(b0)
{
	float4 rect;
	float4 color;
	float border;
	float radius;
};

SamplerState s;
Texture2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	r0.xy = i.texcoord.xy + -(rect.xy);
	r0.xy = -(rect.zw) * float2(0.5, 0.5) + r0.xy;
	r0.xy = -(rect.zw) * float2(0.5, 0.5) + abs(r0.xy);
	r0.xy = r0.xy + radius;
	r0.zw = max(r0.xy, float2(0, 0));
	r0.x = max(r0.y, r0.x);
	r0.x = min(r0.x, 0);
	r0.y = dot(r0.zw, r0.zw);
	r0.y = sqrt(r0.y);
	r0.x = r0.x + r0.y;
	r0.x = r0.x + -(radius);
	r0.y = border * 0.5 + r0.x;
	r0.x = saturate(-(r0.x) + 0.5);
	r0.y = border * 0.5 + -(abs(r0.y));
	r0.y = saturate(r0.y + 0.5);
	r1 = tex.Sample(s, i.texcoord1);
	r2 = -(r1.xyz) * color.xyz + float3(1, 1, 1);
	r1 = r1 * color;
	o.xyz = r0.yyy * r2.xyz + r1.xyz;
	o.w = r0.x * r1.w;

	return o;
}
