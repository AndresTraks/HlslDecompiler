float2 offset : register(c0);
float bias : register(c1);
float scale : register(c2);

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	return float4(sv_position.xy * scale + offset, bias, 1);
}
