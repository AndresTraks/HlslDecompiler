float4 lightPosition;
float4 lightColour;

SamplerState samp;
Texture2D gbuffer0;
Texture2D<uint4> gbuffer1;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	int3 t0 = int3((int2)i.sv_position.xy, 0);
	float3 t1 = gbuffer0.Sample(samp, i.texcoord).xyz;
	int2 t2 = gbuffer1.Load(t0).xy;
	float2 t3 = 0.0000305180438 * float2((float)(uint)(t2.x & 65535), (float)((uint)t2.x >> 16)) - 1;
	float t4 = 1 - abs(t3.x) - abs(t3.y);
	float t5 = max(-t4, 0);
	float2 t6 = t3 + (t3 >= 0 ? -t5 : t5);
	float3 t7 = asfloat(t2.y) * -i.texcoord1 + lightPosition.xyz;
	float t8 = saturate(1 - length(t7) / lightPosition.w);
	float t9 = t8 * t8 * saturate(dot(normalize(float3(t6, t4)), normalize(t7)));
	return float4(t1 * lightColour.xyz * t9, 1);
}
