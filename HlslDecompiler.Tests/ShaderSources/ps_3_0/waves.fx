float time;
float2 frequency;
float4 tint;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float t0 = 0.25 * dot(sin(i.texcoord * frequency + time), cos(-0.5 * time + 12 * i.texcoord.yx)) + 0.5;
	float2 t1 = tan(0.699999988 * i.texcoord);
	return float4(t0 * i.color + t1.x * tint.xyz, saturate(t1.y));
}
