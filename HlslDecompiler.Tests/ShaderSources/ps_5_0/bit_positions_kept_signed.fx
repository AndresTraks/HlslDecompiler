Texture2D<uint> mask;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	uint t0 = mask.Load(int3((int2)sv_position.xy, 0));
	return float4(0.03125, 0.0322580636, 0.0322580636, 0.00392156886) * float4((float)countbits(t0), (float)(int)firstbithigh(t0), (float)(int)firstbitlow(t0), (float)(reversebits(t0) >> 24));
}
