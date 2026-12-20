int lightCount : register(i0);
float3 lightPositions[4];
float3 lightColors[4];
float3 cameraPosition;
float specularPower;
float2 uvScale;
sampler2D diffuseMap : register(s0);
sampler2D normalMap : register(s1);
samplerCUBE envMap : register(s2);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
	float2 texcoord3 : TEXCOORD3;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = 2 * tex2D(normalMap, i.texcoord3 * uvScale).xyz - 1;
	float3 t1 = normalize(i.texcoord1);
	float t2 = dot(i.texcoord2, t1);
	float3 t3 = t1 * -t2 + i.texcoord2;
	float3 t4 = normalize(t3);
	float4 t5 = float4(0.100000001, 0.100000001, 0.100000001, 0);
	float4 t6 = tex2D(diffuseMap, i.texcoord3 * uvScale) * i.color;
	float3 t7 = normalize(t0.x * t4 + t0.y * cross(t1, t4) + t0.z * t1);
	float3 t8 = normalize(cameraPosition - i.texcoord);
	[loop]
	for (int i_ = 0; i_ < lightCount; i_++) {
		float3 t9 = lightPositions[t5.w] - i.texcoord;
		float3 t10 = normalize(t9);
		float t11 = pow(saturate(dot(t7, normalize(t10 + t8))), specularPower) + saturate(dot(t7, t10));
		float t12 = dot(t9, t9) + 1;
		t5.xyz += t11 * lightColors[t5.w] / t12;
		t5.w++;
	}
	float t13 = 1 - saturate(dot(t7, t8));
	float t14 = t13 * t13;
	float t15 = t14 * t14;
	float3 t16 = texCUBE(envMap, reflect(-t8, t7)).xyz;
	return float4(t5.xyz * t6.xyz + t15 * t16, t6.w);
}
