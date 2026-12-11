struct struct1
{
	float3 position;
	float range;
	float4 color;
};

struct1 g_Lights[8];
int g_Index;

float4 main(float4 position : POSITION) : POSITION
{
	return float4(g_Lights[g_Index].color.xyz * g_Lights[g_Index].range + g_Lights[g_Index].position + position.xyz, g_Lights[g_Index].color.w * g_Lights[g_Index].range + position.w + 1);
}
