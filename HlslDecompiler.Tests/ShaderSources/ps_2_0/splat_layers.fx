float4 fogColour;
float3 lightDirection;
float2 layerScale;
float rimPower;
sampler2D splatMap;
sampler2D layer0;
sampler2D layer1;
sampler2D layer2;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
	float texcoord3 : TEXCOORD3;
};

float4 main(PS_IN i) : COLOR
{
	float2 t0 = i.texcoord * layerScale;
	float3 t1 = normalize(i.texcoord1);
	float t2 = saturate(dot(t1, -lightDirection));
	float t3 = pow(1 - saturate(dot(t1, normalize(i.texcoord2))), rimPower);
	float3 t4 = tex2D(splatMap, i.texcoord).xyz;
	return float4(lerp(fogColour.xyz, (tex2D(layer0, t0).xyz * t4.x + tex2D(layer1, t0).xyz * t4.y + tex2D(layer2, t0).xyz * t4.z) * t2 + t3, i.texcoord3), 1);
}
