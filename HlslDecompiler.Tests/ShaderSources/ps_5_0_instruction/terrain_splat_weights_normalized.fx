cbuffer C : register(b0)
{
	float4 tiling;
};

SamplerState s;
Texture2D splat;
Texture2DArray layers;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.z = 0;
	r1 = i.texcoord.xyxy * tiling.yyxx;
	r0.xy = r1.zw;
	r0.xyz = layers.Sample(s, r0.xyz).xyz;
	r1.z = 1;
	r1.xyz = layers.Sample(s, r1.xyz).xyz;
	r2 = splat.Sample(s, i.texcoord.xy);
	r0.w = dot(r2, float4(1, 1, 1, 1));
	r2 = r2 / r0.w;
	r1.xyz = r1.xyz * r2.yyy;
	r0.xyz = r0.xyz * r2.xxx + r1.xyz;
	r1.z = 2;
	r3 = i.texcoord.xyxy * tiling.wwzz;
	r1.xy = r3.zw;
	r1.xyz = layers.Sample(s, r1.xyz).xyz;
	r0.xyz = r1.xyz * r2.zzz + r0.xyz;
	r3.z = 3;
	r1.xyz = layers.Sample(s, r3.xyz).xyz;
	o.xyz = r1.xyz * r2.www + r0.xyz;
	o.w = 1;

	return o;
}
