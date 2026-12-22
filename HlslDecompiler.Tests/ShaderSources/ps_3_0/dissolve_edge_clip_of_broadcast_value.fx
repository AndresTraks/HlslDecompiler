float4 params : register(c0);
float4 edgeColor : register(c1);
sampler2D tex : register(s0);
sampler2D noise : register(s1);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = tex2D(noise, texcoord * params.zw).x - params.x;
	clip(t0);
	float4 t1 = tex2D(tex, texcoord);
	return float4(t0 >= params.y ? t1.xyz : lerp(edgeColor.xyz, t1.xyz, t0 / params.y), t1.w);
}
