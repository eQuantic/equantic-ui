#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> colorTexture_0;
    texture2d<float, access::sample> coverageTexture_0;
    sampler textureSampler_0;
};


#line 472 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 472
    thread KernelContext_0 kernelContext_0;

#line 472
    (&kernelContext_0)->u_0 = u_1;

#line 472
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 472
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 472
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 475
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 120
float sdRoundedRect_0(float2 p_0, float2 halfSize_0, float4 radii_1)
{

#line 120
    float r_0;


    if((p_0.x) >= 0.0f)
    {

#line 123
        if((p_0.y) >= 0.0f)
        {

#line 123
            r_0 = radii_1.z;

#line 123
        }
        else
        {

#line 123
            r_0 = radii_1.y;

#line 123
        }

#line 123
    }
    else
    {

#line 124
        if((p_0.y) >= 0.0f)
        {

#line 124
            r_0 = radii_1.w;

#line 124
        }
        else
        {

#line 124
            r_0 = radii_1.x;

#line 124
        }

#line 123
    }

    float2 q_0 = abs(p_0) - (halfSize_0 - float2(r_0) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_0;
}


#line 231
float cornerRadius_0(float4 radii_2, bool left_0, bool top_0)
{

#line 231
    float _S2;

    if(left_0)
    {

#line 233
        if(top_0)
        {

#line 233
            _S2 = radii_2.x;

#line 233
        }
        else
        {

#line 233
            _S2 = radii_2.w;

#line 233
        }

#line 233
    }
    else
    {

#line 233
        if(top_0)
        {

#line 233
            _S2 = radii_2.y;

#line 233
        }
        else
        {

#line 233
            _S2 = radii_2.z;

#line 233
        }

#line 233
    }

#line 233
    return _S2;
}

float sdInnerBorder_0(float2 p_1, float2 halfSize_1, float4 radii_3, float4 widths_0)
{
    float _S3 = widths_0.x;

#line 238
    float _S4 = widths_0.z;

#line 238
    float _S5 = halfSize_1.x - (_S3 + _S4) / 2.0f;

#line 238
    float _S6 = widths_0.y;

#line 238
    float _S7 = widths_0.w;

#line 238
    float _S8 = halfSize_1.y - (_S6 + _S7) / 2.0f;

#line 238
    bool _S9;
    if(_S5 <= 0.0f)
    {

#line 239
        _S9 = true;

#line 239
    }
    else
    {

#line 239
        _S9 = _S8 <= 0.0f;

#line 239
    }

#line 239
    if(_S9)
    {

#line 239
        return 3.40282306073709653e+38f;
    }
    float _S10 = p_1.x - (_S3 - _S4) / 2.0f;

#line 241
    float _S11 = p_1.y - (_S6 - _S7) / 2.0f;
    bool left_1 = _S10 < 0.0f;
    bool top_1 = _S11 < 0.0f;
    float r_1 = cornerRadius_0(radii_3, left_1, top_1);

#line 244
    float _S12;
    if(left_1)
    {

#line 245
        _S12 = _S3;

#line 245
    }
    else
    {

#line 245
        _S12 = _S4;

#line 245
    }

#line 245
    float _S13 = max(0.0f, r_1 - _S12);
    if(top_1)
    {

#line 246
        _S12 = _S6;

#line 246
    }
    else
    {

#line 246
        _S12 = _S7;

#line 246
    }

#line 246
    float _S14 = max(0.0f, r_1 - _S12);
    float _S15 = abs(_S10);

#line 247
    float qx_0 = _S15 - (_S5 - _S13);
    float _S16 = abs(_S11);

#line 248
    float qy_0 = _S16 - (_S8 - _S14);
    if(_S13 > 0.0f)
    {

#line 249
        _S9 = _S14 > 0.0f;

#line 249
    }
    else
    {

#line 249
        _S9 = false;

#line 249
    }

#line 249
    if(_S9)
    {

#line 249
        _S9 = qx_0 > 0.0f;

#line 249
    }
    else
    {

#line 249
        _S9 = false;

#line 249
    }

#line 249
    if(_S9)
    {

#line 249
        _S9 = qy_0 > 0.0f;

#line 249
    }
    else
    {

#line 249
        _S9 = false;

#line 249
    }

#line 249
    if(_S9)
    {
        float k0_0 = sqrt(qx_0 / _S13 * (qx_0 / _S13) + qy_0 / _S14 * (qy_0 / _S14));
        float _S17 = _S13 * _S13;

#line 252
        float _S18 = _S14 * _S14;
        return k0_0 * (k0_0 - 1.0f) / sqrt(qx_0 / _S17 * (qx_0 / _S17) + qy_0 / _S18 * (qy_0 / _S18));
    }

    float mx_0 = _S15 - _S5;
    float my_0 = _S16 - _S8;
    float _S19 = max(mx_0, 0.0f);

#line 258
    float _S20 = max(my_0, 0.0f);
    return sqrt(_S19 * _S19 + _S20 * _S20) + min(max(mx_0, my_0), 0.0f);
}

float nearestGap_0(float fewer_0, float more_0, float nominal_0)
{

#line 262
    bool _S21;

    if(more_0 <= 0.0f)
    {

#line 264
        _S21 = true;

#line 264
    }
    else
    {

#line 264
        _S21 = (abs(fewer_0 - nominal_0)) < (abs(more_0 - nominal_0));

#line 264
    }

#line 264
    float _S22;

#line 264
    if(_S21)
    {

#line 264
        _S22 = fewer_0;

#line 264
    }
    else
    {

#line 264
        _S22 = more_0;

#line 264
    }

#line 264
    return _S22;
}


float linePattern_0(float s_0, float t_0, float length_0, float width_0, int lineKind_0, bool closed_0, float scale_0)
{
    bool dotted_0 = lineKind_0 == int(2);
    float pixels_0 = width_0 * scale_0;

#line 271
    float dash_0;
    if(dotted_0)
    {

#line 272
        dash_0 = width_0;

#line 272
    }
    else
    {

#line 272
        if(pixels_0 < 3.0f)
        {

#line 272
            dash_0 = 3.0f * width_0;

#line 272
        }
        else
        {

#line 272
            dash_0 = 2.0f * width_0;

#line 272
        }

#line 272
    }

#line 272
    float gap_0;
    if(dotted_0)
    {

#line 273
        gap_0 = width_0;

#line 273
    }
    else
    {

#line 273
        if(pixels_0 < 3.0f)
        {

#line 273
            gap_0 = 2.0f * width_0;

#line 273
        }
        else
        {

#line 273
            gap_0 = width_0;

#line 273
        }

#line 273
    }
    float _S23 = dash_0 + gap_0;

#line 274
    if(!(_S23 > 0.0f))
    {

#line 274
        return 1.0f;
    }
    if(closed_0)
    {
        float fewest_0 = floor(length_0 / _S23);
        if(fewest_0 < 1.0f)
        {

#line 279
            return 1.0f;
        }

#line 280
        float _S24 = fewest_0 + 1.0f;

#line 280
        gap_0 = nearestGap_0((length_0 - fewest_0 * dash_0) / fewest_0, (length_0 - _S24 * dash_0) / _S24, gap_0);

#line 276
    }
    else
    {



        float _S25 = 2.0f * dash_0;

#line 282
        if(length_0 <= _S25)
        {
            return 1.0f;
        }
        else
        {

#line 286
            float _S26 = _S25 + gap_0;

#line 286
            if(length_0 <= _S26)
            {
                float squeeze_0 = length_0 / _S26;

                float gap_1 = gap_0 * squeeze_0;

#line 290
                dash_0 = dash_0 * squeeze_0;

#line 290
                gap_0 = gap_1;

#line 286
            }
            else
            {

#line 294
                float fewest_1 = floor((length_0 + gap_0) / _S23);

#line 294
                gap_0 = nearestGap_0((length_0 - fewest_1 * dash_0) / (fewest_1 - 1.0f), (length_0 - (fewest_1 + 1.0f) * dash_0) / fewest_1, gap_0);

#line 286
            }

#line 282
        }

#line 276
    }

#line 298
    float period_0 = dash_0 + gap_0;

#line 298
    bool _S27;

    if(dotted_0)
    {

#line 300
        _S27 = pixels_0 > 3.0f;

#line 300
    }
    else
    {

#line 300
        _S27 = false;

#line 300
    }

#line 300
    float distance_0;

#line 300
    if(_S27)
    {
        if(closed_0)
        {

#line 302
            distance_0 = 0.0f;

#line 302
        }
        else
        {

#line 302
            distance_0 = dash_0 / 2.0f;

#line 302
        }
        float nearest_0 = floor((s_0 - distance_0) / period_0 + 0.5f);

#line 303
        float nearest_1;
        if(!closed_0)
        {

#line 304
            nearest_1 = clamp(nearest_0, 0.0f, floor((length_0 - dash_0) / period_0 + 0.5f));

#line 304
        }
        else
        {

#line 304
            nearest_1 = nearest_0;

#line 304
        }
        float along_0 = s_0 - (nearest_1 * period_0 + distance_0);

#line 305
        distance_0 = sqrt(along_0 * along_0 + t_0 * t_0) - width_0 / 2.0f;

#line 300
    }
    else
    {

#line 308
        bool _S28 = !closed_0;

#line 308
        if(_S28)
        {

#line 308
            _S27 = s_0 <= dash_0;

#line 308
        }
        else
        {

#line 308
            _S27 = false;

#line 308
        }

#line 308
        if(_S27)
        {

#line 308
            distance_0 = s_0 - dash_0;

#line 308
        }
        else
        {

            if(_S28)
            {

#line 312
                _S27 = s_0 >= (length_0 - dash_0);

#line 312
            }
            else
            {

#line 312
                _S27 = false;

#line 312
            }

#line 312
            if(_S27)
            {

#line 312
                distance_0 = length_0 - dash_0 - s_0;

#line 312
            }
            else
            {



                float phase_0 = s_0 - floor(s_0 / period_0) * period_0;
                if(phase_0 <= dash_0)
                {

#line 319
                    dash_0 = - min(phase_0, dash_0 - phase_0);

#line 319
                }
                else
                {

#line 319
                    dash_0 = min(phase_0 - dash_0, period_0 - phase_0);

#line 319
                }

#line 319
                distance_0 = dash_0;

#line 312
            }

#line 308
        }

#line 300
    }

#line 321
    return clamp(0.5f - distance_0 * scale_0, 0.0f, 1.0f);
}


#line 382
float closedLine_0(float2 p_2, float2 halfSize_2, float4 radii_4, float width_1, int lineKind_1, float scale_1)
{
    float hw_0 = halfSize_2.x - width_1 / 2.0f;
    float hh_0 = halfSize_2.y - width_1 / 2.0f;
    float _S29 = max(0.0f, radii_4.x - width_1 / 2.0f);
    float _S30 = max(0.0f, radii_4.y - width_1 / 2.0f);
    float _S31 = max(0.0f, radii_4.z - width_1 / 2.0f);
    float _S32 = max(0.0f, radii_4.w - width_1 / 2.0f);

    float _S33 = 2.0f * hw_0;

#line 391
    float _S34 = max(0.0f, _S33 - _S29 - _S30);
    float _S35 = 2.0f * hh_0;

#line 392
    float _S36 = max(0.0f, _S35 - _S30 - _S31);
    float _S37 = max(0.0f, _S33 - _S31 - _S32);
    float _S38 = max(0.0f, _S35 - _S32 - _S29);
    float rightStart_0 = _S34 + 1.57079625129699707f * _S30;
    float _S39 = rightStart_0 + _S36;

#line 396
    float bottomStart_0 = _S39 + 1.57079625129699707f * _S31;
    float _S40 = bottomStart_0 + _S37;

#line 397
    float leftStart_0 = _S40 + 1.57079625129699707f * _S32;
    float length_1 = leftStart_0 + _S38 + 1.57079625129699707f * _S29;

    float _S41 = p_2.x;

#line 400
    bool left_2 = _S41 < 0.0f;
    float _S42 = p_2.y;

#line 401
    bool top_2 = _S42 < 0.0f;

#line 401
    float r_2;
    if(left_2)
    {

#line 402
        if(top_2)
        {

#line 402
            r_2 = _S29;

#line 402
        }
        else
        {

#line 402
            r_2 = _S32;

#line 402
        }

#line 402
    }
    else
    {

#line 402
        if(top_2)
        {

#line 402
            r_2 = _S30;

#line 402
        }
        else
        {

#line 402
            r_2 = _S31;

#line 402
        }

#line 402
    }
    float _S43 = abs(_S41);

#line 403
    float qx_1 = _S43 - (hw_0 - r_2);
    float _S44 = abs(_S42);

#line 404
    float qy_1 = _S44 - (hh_0 - r_2);

#line 404
    bool _S45;



    if(r_2 > 0.0f)
    {

#line 408
        _S45 = qx_1 > 0.0f;

#line 408
    }
    else
    {

#line 408
        _S45 = false;

#line 408
    }

#line 408
    if(_S45)
    {

#line 408
        _S45 = qy_1 > 0.0f;

#line 408
    }
    else
    {

#line 408
        _S45 = false;

#line 408
    }

#line 408
    float s_1;

#line 408
    float t_1;

#line 408
    if(_S45)
    {
        float phi_0 = atan2(qx_1, qy_1);
        float _S46 = sqrt(qx_1 * qx_1 + qy_1 * qy_1) - r_2;
        if(top_2)
        {

#line 412
            if(left_2)
            {

#line 412
                r_2 = length_1 - r_2 * phi_0;

#line 412
            }
            else
            {

#line 412
                r_2 = _S34 + r_2 * phi_0;

#line 412
            }

#line 412
        }
        else
        {

#line 413
            if(left_2)
            {

#line 413
                r_2 = _S40 + r_2 * phi_0;

#line 413
            }
            else
            {

#line 413
                r_2 = _S39 + r_2 * (1.57079625129699707f - phi_0);

#line 413
            }

#line 412
        }

#line 412
        s_1 = r_2;

#line 412
        t_1 = _S46;

#line 408
    }
    else
    {

#line 415
        float _S47 = _S44 - hh_0;

#line 415
        float _S48 = _S43 - hw_0;

#line 415
        if(_S47 >= _S48)
        {

            if(top_2)
            {

#line 418
                r_2 = clamp(_S41 + hw_0 - _S29, 0.0f, _S34);

#line 418
            }
            else
            {

#line 418
                r_2 = bottomStart_0 + clamp(hw_0 - _S31 - _S41, 0.0f, _S37);

#line 418
            }

#line 418
            s_1 = r_2;

#line 418
            t_1 = _S47;

#line 415
        }
        else
        {

#line 423
            if(left_2)
            {

#line 423
                r_2 = leftStart_0 + clamp(hh_0 - _S32 - _S42, 0.0f, _S38);

#line 423
            }
            else
            {

#line 423
                r_2 = rightStart_0 + clamp(_S42 + hh_0 - _S30, 0.0f, _S36);

#line 423
            }

#line 423
            s_1 = r_2;

#line 423
            t_1 = _S48;

#line 415
        }

#line 408
    }

#line 425
    return linePattern_0(s_1, t_1, length_1, width_1, lineKind_1, true, scale_1);
}


#line 325
float3 cornerArc_0(float radius_0, float width_2, float beside_0)
{
    if(radius_0 <= 0.0f)
    {

#line 327
        return float3(0.0f, 0.0f, 0.0f);
    }

#line 328
    float _S49 = max(0.0f, radius_0 - (width_2 + beside_0) / 4.0f);
    float a_0 = beside_0 * beside_0 + width_2 * width_2;
    float b_0 = -2.0f * radius_0 * (beside_0 + width_2);

    float disc_0 = b_0 * b_0 - 4.0f * a_0 * (2.0f * radius_0 * radius_0 - _S49 * _S49);

#line 332
    bool _S50;

    if(a_0 <= 0.0f)
    {

#line 334
        _S50 = true;

#line 334
    }
    else
    {

#line 334
        _S50 = disc_0 < 0.0f;

#line 334
    }

#line 334
    float angle_0;

#line 334
    if(_S50)
    {
        if(beside_0 < width_2)
        {

#line 336
            angle_0 = 1.57079625129699707f;

#line 336
        }
        else
        {

#line 336
            angle_0 = 0.0f;

#line 336
        }

#line 334
    }
    else
    {



        float at_0 = (- b_0 - sqrt(disc_0)) / (2.0f * a_0);

#line 340
        angle_0 = clamp(atan2(radius_0 - at_0 * beside_0, radius_0 - at_0 * width_2), 0.0f, 1.57079625129699707f);

#line 334
    }

#line 343
    return float3(_S49, angle_0, _S49 * angle_0);
}

float sideLine_0(float2 p_3, float2 halfSize_3, float4 radii_5, float4 widths_1, bool horizontal_0, int lineKind_2, float scale_2)
{
    float _S51 = p_3.x;

#line 348
    bool left_3 = _S51 < 0.0f;
    float _S52 = p_3.y;

#line 349
    bool top_3 = _S52 < 0.0f;
    float _S53 = halfSize_3.x;

#line 350
    float u_2 = _S53 - abs(_S51);
    float _S54 = halfSize_3.y;

#line 351
    float v_0 = _S54 - abs(_S52);

#line 351
    float width_3;
    if(horizontal_0)
    {

#line 352
        if(top_3)
        {

#line 352
            width_3 = widths_1.y;

#line 352
        }
        else
        {

#line 352
            width_3 = widths_1.w;

#line 352
        }

#line 352
    }
    else
    {

#line 352
        if(left_3)
        {

#line 352
            width_3 = widths_1.x;

#line 352
        }
        else
        {

#line 352
            width_3 = widths_1.z;

#line 352
        }

#line 352
    }

#line 352
    float beside_1;
    if(horizontal_0)
    {

#line 353
        if(left_3)
        {

#line 353
            beside_1 = widths_1.x;

#line 353
        }
        else
        {

#line 353
            beside_1 = widths_1.z;

#line 353
        }

#line 353
    }
    else
    {

#line 353
        if(top_3)
        {

#line 353
            beside_1 = widths_1.y;

#line 353
        }
        else
        {

#line 353
            beside_1 = widths_1.w;

#line 353
        }

#line 353
    }

#line 353
    float other_0;
    if(horizontal_0)
    {

#line 354
        if(left_3)
        {

#line 354
            other_0 = widths_1.z;

#line 354
        }
        else
        {

#line 354
            other_0 = widths_1.x;

#line 354
        }

#line 354
    }
    else
    {

#line 354
        if(top_3)
        {

#line 354
            other_0 = widths_1.w;

#line 354
        }
        else
        {

#line 354
            other_0 = widths_1.y;

#line 354
        }

#line 354
    }
    float here_0 = cornerRadius_0(radii_5, left_3, top_3);

#line 355
    float there_0;
    if(horizontal_0)
    {

#line 356
        there_0 = cornerRadius_0(radii_5, !left_3, top_3);

#line 356
    }
    else
    {

#line 356
        there_0 = cornerRadius_0(radii_5, left_3, !top_3);

#line 356
    }

#line 356
    float span_0;
    if(horizontal_0)
    {

#line 357
        span_0 = 2.0f * _S53;

#line 357
    }
    else
    {

#line 357
        span_0 = 2.0f * _S54;

#line 357
    }

#line 357
    float along_1;
    if(horizontal_0)
    {

#line 358
        along_1 = u_2;

#line 358
    }
    else
    {

#line 358
        along_1 = v_0;

#line 358
    }

#line 358
    float across_0;
    if(horizontal_0)
    {

#line 359
        across_0 = v_0;

#line 359
    }
    else
    {

#line 359
        across_0 = u_2;

#line 359
    }

    float3 near_0 = cornerArc_0(here_0, width_3, beside_1);

    float _S55 = near_0.z;

#line 363
    float length_2 = _S55 + max(0.0f, span_0 - here_0 - there_0) + cornerArc_0(there_0, width_3, other_0).z;

#line 363
    bool _S56;



    if(here_0 > 0.0f)
    {

#line 367
        _S56 = along_1 < here_0;

#line 367
    }
    else
    {

#line 367
        _S56 = false;

#line 367
    }

#line 367
    float s_2;

#line 367
    float t_2;

#line 367
    if(_S56)
    {
        float _S57 = here_0 - along_1;

#line 369
        float _S58 = here_0 - across_0;

#line 369
        float _S59 = near_0.y;
        float _S60 = near_0.x;
        float _S61 = sqrt(_S57 * _S57 + _S58 * _S58) - _S60;

#line 371
        s_2 = _S60 * (_S59 - clamp(atan2(max(_S57, 0.0f), _S58), 0.0f, _S59));

#line 371
        t_2 = _S61;

#line 367
    }
    else
    {

#line 376
        float _S62 = across_0 - width_3 / 2.0f;

#line 376
        s_2 = _S55 + (along_1 - here_0);

#line 376
        t_2 = _S62;

#line 367
    }

#line 378
    if(horizontal_0)
    {

#line 378
        _S56 = !left_3;

#line 378
    }
    else
    {

#line 378
        _S56 = !top_3;

#line 378
    }

#line 378
    if(_S56)
    {

#line 378
        s_2 = length_2 - s_2;

#line 378
    }
    return linePattern_0(clamp(s_2, 0.0f, length_2), t_2, length_2, width_3, lineKind_2, false, scale_2);
}


#line 429
float borderCoverage_0(float2 p_4, float2 halfSize_4, float4 radii_6, float4 widths_2, float4 over_0, int code_0, float scale_3)
{
    float outer_0 = clamp(0.5f - sdRoundedRect_0(p_4, halfSize_4, radii_6) * scale_3, 0.0f, 1.0f);
    if(outer_0 <= 0.0f)
    {

#line 432
        return 0.0f;
    }

#line 433
    float band_0 = outer_0 - clamp(0.5f - sdInnerBorder_0(p_4, halfSize_4, radii_6, widths_2) * scale_3, 0.0f, 1.0f);
    if(band_0 <= 0.0f)
    {

#line 434
        return 0.0f;
    }
    int painted_0 = code_0 & int(15);
    int lineKind_3 = code_0 >> 4U;
    float _S63 = p_4.x;

#line 438
    bool left_4 = _S63 < 0.0f;
    float _S64 = p_4.y;

#line 439
    bool top_4 = _S64 < 0.0f;
    float u_3 = halfSize_4.x - abs(_S63);
    float v_1 = halfSize_4.y - abs(_S64);

#line 441
    float wx_0;
    if(left_4)
    {

#line 442
        wx_0 = widths_2.x;

#line 442
    }
    else
    {

#line 442
        wx_0 = widths_2.z;

#line 442
    }

#line 442
    float wy_0;
    if(top_4)
    {

#line 443
        wy_0 = widths_2.y;

#line 443
    }
    else
    {

#line 443
        wy_0 = widths_2.w;

#line 443
    }

#line 443
    float horizontal_1;
    if(wy_0 <= 0.0f)
    {

#line 444
        horizontal_1 = 0.0f;

#line 444
    }
    else
    {

#line 444
        if(wx_0 <= 0.0f)
        {

#line 444
            wx_0 = 1.0f;

#line 444
        }
        else
        {

#line 444
            wx_0 = clamp(0.5f + (u_3 * wy_0 - v_1 * wx_0) / sqrt(wx_0 * wx_0 + wy_0 * wy_0) * scale_3, 0.0f, 1.0f);

#line 444
        }

#line 444
        horizontal_1 = wx_0;

#line 444
    }

    float vertical_0 = 1.0f - horizontal_1;

#line 446
    int horizontalSide_0;

    if(top_4)
    {

#line 448
        horizontalSide_0 = int(1);

#line 448
    }
    else
    {

#line 448
        horizontalSide_0 = int(4);

#line 448
    }

#line 448
    int verticalSide_0;
    if(left_4)
    {

#line 449
        verticalSide_0 = int(8);

#line 449
    }
    else
    {

#line 449
        verticalSide_0 = int(2);

#line 449
    }

#line 449
    bool closed_1;

    if(lineKind_3 != int(0))
    {

#line 451
        closed_1 = painted_0 == int(15);

#line 451
    }
    else
    {

#line 451
        closed_1 = false;

#line 451
    }
    if(closed_1)
    {

#line 452
        closed_1 = (widths_2.x) == (widths_2.y);

#line 452
    }
    else
    {

#line 452
        closed_1 = false;

#line 452
    }

#line 452
    if(closed_1)
    {

#line 452
        closed_1 = (widths_2.z) == (widths_2.y);

#line 452
    }
    else
    {

#line 452
        closed_1 = false;

#line 452
    }

#line 452
    if(closed_1)
    {

#line 452
        closed_1 = (widths_2.w) == (widths_2.y);

#line 452
    }
    else
    {

#line 452
        closed_1 = false;

#line 452
    }
    if(closed_1)
    {

#line 453
        if((radii_6.x) > 0.0f)
        {

#line 453
            closed_1 = true;

#line 453
        }
        else
        {

#line 453
            closed_1 = (radii_6.y) > 0.0f;

#line 453
        }

#line 453
        if(closed_1)
        {

#line 453
            closed_1 = true;

#line 453
        }
        else
        {

#line 453
            closed_1 = (radii_6.z) > 0.0f;

#line 453
        }

#line 453
        if(closed_1)
        {

#line 453
            closed_1 = true;

#line 453
        }
        else
        {

#line 453
            closed_1 = (radii_6.w) > 0.0f;

#line 453
        }

#line 453
    }
    else
    {

#line 453
        closed_1 = false;

#line 453
    }

#line 453
    float mine_0;
    if(closed_1)
    {

#line 454
        mine_0 = closedLine_0(p_4, halfSize_4, radii_6, widths_2.y, lineKind_3, scale_3);

#line 454
    }
    else
    {



        if(horizontal_1 > 0.0f)
        {

#line 460
            closed_1 = (painted_0 & horizontalSide_0) != int(0);

#line 460
        }
        else
        {

#line 460
            closed_1 = false;

#line 460
        }

#line 460
        if(closed_1)
        {

#line 461
            if(lineKind_3 == int(0))
            {

#line 461
                wx_0 = 1.0f;

#line 461
            }
            else
            {

#line 461
                wx_0 = sideLine_0(p_4, halfSize_4, radii_6, widths_2, true, lineKind_3, scale_3);

#line 461
            }

#line 461
            mine_0 = horizontal_1 * wx_0;

#line 460
        }
        else
        {

#line 460
            mine_0 = 0.0f;

#line 460
        }

        if(vertical_0 > 0.0f)
        {

#line 462
            closed_1 = (painted_0 & verticalSide_0) != int(0);

#line 462
        }
        else
        {

#line 462
            closed_1 = false;

#line 462
        }

#line 462
        if(closed_1)
        {

#line 463
            if(lineKind_3 == int(0))
            {

#line 463
                wx_0 = 1.0f;

#line 463
            }
            else
            {

#line 463
                wx_0 = sideLine_0(p_4, halfSize_4, radii_6, widths_2, false, lineKind_3, scale_3);

#line 463
            }

#line 463
            mine_0 = mine_0 + vertical_0 * wx_0;

#line 462
        }

#line 454
    }

#line 465
    if(mine_0 <= 0.0f)
    {

#line 465
        return 0.0f;
    }
    if(top_4)
    {

#line 467
        wx_0 = over_0.y;

#line 467
    }
    else
    {

#line 467
        wx_0 = over_0.w;

#line 467
    }

#line 467
    float _S65 = horizontal_1 * wx_0;

#line 467
    if(left_4)
    {

#line 467
        wx_0 = over_0.x;

#line 467
    }
    else
    {

#line 467
        wx_0 = over_0.z;

#line 467
    }
    return clamp(band_0 * mine_0 / max(1.0f - band_0 * (_S65 + vertical_0 * wx_0), 0.00009999999747379f), 0.0f, 1.0f);
}


#line 132
float erfApprox_0(float x_0)
{
    float a_1 = abs(x_0);
    float d_0 = 1.0f + a_1 * (0.27839300036430359f + a_1 * (0.23038899898529053f + a_1 * (0.00097200000891462f + a_1 * 0.07810799777507782f)));
    float d_1 = d_0 * d_0;

    float r_3 = 1.0f - 1.0f / (d_1 * d_1);

#line 138
    float _S66;
    if(x_0 < 0.0f)
    {

#line 139
        _S66 = - r_3;

#line 139
    }
    else
    {

#line 139
        _S66 = r_3;

#line 139
    }

#line 139
    return _S66;
}

float cornerInset_0(float radius_1, float depth_0)
{

#line 142
    bool _S67;

    if(radius_1 <= 0.0f)
    {

#line 144
        _S67 = true;

#line 144
    }
    else
    {

#line 144
        _S67 = depth_0 <= 0.0f;

#line 144
    }

#line 144
    if(_S67)
    {

#line 144
        return 0.0f;
    }

#line 145
    float _S68 = min(depth_0, radius_1);
    return radius_1 - sqrt(max(0.0f, radius_1 * radius_1 - _S68 * _S68));
}



float shadowCoverage_0(float2 p_5, float2 halfSize_5, float4 radii_7, float blur_0, float deviceScale_0)
{
    float _S69 = halfSize_5.x;

#line 153
    bool _S70;

#line 153
    if(_S69 <= 0.0f)
    {

#line 153
        _S70 = true;

#line 153
    }
    else
    {

#line 153
        _S70 = (halfSize_5.y) <= 0.0f;

#line 153
    }

#line 153
    if(_S70)
    {

#line 153
        return 0.0f;
    }

#line 154
    if(blur_0 <= 0.0f)
    {

#line 154
        return clamp(0.5f - sdRoundedRect_0(p_5, halfSize_5, radii_7) * deviceScale_0, 0.0f, 1.0f);
    }
    float sigma_0 = max(blur_0 * deviceScale_0 / 2.0f, 0.28867512941360474f) / deviceScale_0;
    float k_0 = 1.0f / (sigma_0 * 1.41421353816986084f);
    float _S71 = radii_7.x;

#line 158
    if(_S71 <= 0.0f)
    {

#line 158
        _S70 = (radii_7.y) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S70 = false;

#line 158
    }

#line 158
    if(_S70)
    {

#line 158
        _S70 = (radii_7.z) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S70 = false;

#line 158
    }

#line 158
    if(_S70)
    {

#line 158
        _S70 = (radii_7.w) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S70 = false;

#line 158
    }

#line 158
    if(_S70)
    {
        float _S72 = p_5.x;
        float _S73 = halfSize_5.y;

#line 161
        float _S74 = p_5.y;

#line 160
        return 0.25f * (erfApprox_0((_S69 - _S72) * k_0) - erfApprox_0((- _S69 - _S72) * k_0)) * (erfApprox_0((_S73 - _S74) * k_0) - erfApprox_0((- _S73 - _S74) * k_0));
    }


    float _S75 = halfSize_5.y;

#line 164
    float _S76 = p_5.y;

#line 164
    float _S77 = 3.0f * sigma_0;

#line 164
    float _S78 = max(- _S75, _S76 - _S77);
    float _S79 = min(_S75, _S76 + _S77);
    if(_S79 <= _S78)
    {

#line 166
        return 0.0f;
    }
    float _S80 = (_S79 - _S78) / 8.0f;

#line 168
    float previous_0 = erfApprox_0((_S78 - _S76) * k_0);

#line 168
    int i_0 = int(0);

#line 168
    float sum_0 = 0.0f;


    for(;;)
    {

#line 171
        if(i_0 < int(8))
        {
        }
        else
        {

#line 171
            break;
        }
        float _S81 = float(i_0);

#line 173
        float next_0 = erfApprox_0((_S78 + _S80 * (_S81 + 1.0f) - _S76) * k_0);
        float y_0 = _S78 + _S80 * (_S81 + 0.5f);


        float _S82 = radii_7.w;

        float _S83 = radii_7.y;
        float _S84 = radii_7.z;
        float _S85 = p_5.x;

#line 181
        float sum_1 = sum_0 + (next_0 - previous_0) * (erfApprox_0((_S69 - max(cornerInset_0(_S83, _S83 - _S75 - y_0), cornerInset_0(_S84, y_0 - (_S75 - _S84))) - _S85) * k_0) - erfApprox_0((- _S69 + max(cornerInset_0(_S71, _S71 - _S75 - y_0), cornerInset_0(_S82, y_0 - (_S75 - _S82))) - _S85) * k_0));

#line 171
        int _S86 = i_0 + int(1);

#line 171
        previous_0 = next_0;

#line 171
        i_0 = _S86;

#line 171
        sum_0 = sum_1;

#line 171
    }

#line 184
    return 0.25f * sum_0;
}


#line 192
float sdAnnularSector_0(float2 p_6, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S87 = p_6.x;

#line 202
    float _S88 = p_6.y;

#line 202
    float qx_2 = cosMid_0 * _S87 + sinMid_0 * _S88;
    float qy_2 = abs(- sinMid_0 * _S87 + cosMid_0 * _S88);
    float r_4 = sqrt(qx_2 * qx_2 + qy_2 * qy_2);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_2 * sinHalf_0 - qy_2 * cosHalf_0;

#line 208
    float d_2;


    if(w_0 >= rounding_0)
    {

#line 211
        d_2 = max(max(rIn_0 - r_4, r_4 - rOut_0), rounding_0 - w_0);

#line 211
    }
    else
    {

#line 218
        float _S89 = rounding_0 * rounding_0;

#line 217
        float s_3 = clamp(qx_2 * cosHalf_0 + qy_2 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S89, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S89, 0.0f)));

#line 222
        float dx_0 = qx_2 - (s_3 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_2 - (s_3 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 223
        d_2 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 211
    }

#line 226
    return d_2 - rounding_0;
}


#line 87
float stopValue_0(int index_0, int block_0, KernelContext_0 thread* kernelContext_1)
{
    int width_4 = int(kernelContext_1->u_0->colorA_0.x);
    int _S90 = index_0 % width_4;

#line 90
    int _S91 = block_0 * int(kernelContext_1->u_0->colorA_0.y);

#line 90
    int _S92 = index_0 / width_4;

#line 90
    int3 _S93 = int3(_S90, _S91 + _S92, int(0));

#line 90
    return ((kernelContext_1->colorTexture_0).read(vec<uint,2>(((_S93)).xy), uint(((_S93)).z))).x;
}


#line 87
float stopValue_1(int index_1, int block_1, KernelContext_0 thread* kernelContext_2)
{
    int width_5 = int(kernelContext_2->u_0->colorA_0.x);
    int _S94 = index_1 % width_5;

#line 90
    int _S95 = block_1 * int(kernelContext_2->u_0->colorA_0.y);

#line 90
    int _S96 = index_1 / width_5;

#line 90
    int3 _S97 = int3(_S94, _S95 + _S96, int(0));

#line 90
    return ((kernelContext_2->colorTexture_0).read(vec<uint,2>(((_S97)).xy), uint(((_S97)).z))).x;
}

float4 stopColor_0(int index_2, KernelContext_0 thread* kernelContext_3)
{

#line 93
    float _S98 = stopValue_1(index_2, int(1), kernelContext_3);

#line 93
    float _S99 = stopValue_1(index_2, int(2), kernelContext_3);

#line 93
    float _S100 = stopValue_1(index_2, int(3), kernelContext_3);

#line 93
    float _S101 = stopValue_1(index_2, int(4), kernelContext_3);

    return float4(_S98, _S99, _S100, _S101);
}


#line 77
float4 gradientColor_0(float4 from_0, float4 to_0, float t_3, float premultiplied_0)
{
    if(premultiplied_0 < 0.5f)
    {

#line 79
        return mix(from_0, to_0, float4(t_3) );
    }

#line 80
    float _S102 = from_0.w;

#line 80
    float _S103 = to_0.w;

#line 80
    float4 mixed_0 = mix(float4(from_0.xyz * float3(_S102) , _S102), float4(to_0.xyz * float3(_S103) , _S103), float4(t_3) );
    float _S104 = mixed_0.w;

#line 81
    float4 _S105;

#line 81
    if(_S104 > 0.0f)
    {

#line 81
        _S105 = float4(mixed_0.xyz / float3(_S104) , _S104);

#line 81
    }
    else
    {

#line 81
        _S105 = float4(0.0f, 0.0f, 0.0f, 0.0f);

#line 81
    }

#line 81
    return _S105;
}


#line 100
float4 tableColor_0(float t_4, KernelContext_0 thread* kernelContext_4)
{
    int count_0 = int(kernelContext_4->u_0->colorA_0.z);
    if(t_4 != t_4)
    {

#line 103
        float4 _S106 = stopColor_0(count_0 - int(1), kernelContext_4);

#line 103
        return _S106;
    }

#line 103
    int low_0 = int(0);

#line 103
    int high_0 = count_0;


    for(;;)
    {

#line 106
        if(low_0 < high_0)
        {
        }
        else
        {

#line 106
            break;
        }
        int middle_0 = (low_0 + high_0) / int(2);

#line 108
        float _S107 = stopValue_0(middle_0, int(0), kernelContext_4);
        if(_S107 <= t_4)
        {

#line 109
            low_0 = middle_0 + int(1);

#line 109
        }
        else
        {

#line 109
            high_0 = middle_0;

#line 109
        }

#line 106
    }

#line 111
    int at_1 = low_0 - int(1);
    if(at_1 < int(0))
    {

#line 112
        float4 _S108 = stopColor_0(int(0), kernelContext_4);

#line 112
        return _S108;
    }

#line 113
    int _S109 = count_0 - int(1);

#line 113
    if(at_1 == _S109)
    {

#line 113
        float4 _S110 = stopColor_0(_S109, kernelContext_4);

#line 113
        return _S110;
    }

#line 113
    float _S111 = stopValue_0(at_1, int(0), kernelContext_4);

    int _S112 = at_1 + int(1);

#line 115
    float _S113 = stopValue_0(_S112, int(0), kernelContext_4);

#line 115
    float4 _S114 = stopColor_0(at_1, kernelContext_4);

#line 115
    float4 _S115 = stopColor_0(_S112, kernelContext_4);
    return gradientColor_0(_S114, _S115, clamp((t_4 - _S111) / (_S113 - _S111), 0.0f, 1.0f), kernelContext_4->u_0->flags_0.w);
}


#line 116
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 480
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 480
    thread KernelContext_0 kernelContext_5;

#line 480
    (&kernelContext_5)->u_0 = u_4;

#line 480
    (&kernelContext_5)->colorTexture_0 = colorTexture_2;

#line 480
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_2;

#line 480
    (&kernelContext_5)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S116 = pixel_0.x;

#line 485
    float _S117 = pixel_0.y;

#line 485
    float _S118 = _S116 * u_4->inv0_0.x + _S117 * u_4->inv0_0.y + u_4->inv0_0.z;
    float _S119 = _S116 * u_4->inv1_0.x + _S117 * u_4->inv1_0.y + u_4->inv1_0.z;

#line 484
    float2 local_0 = float2(_S118, _S119);

#line 484
    float coverage_0;

#line 484
    float dx_1;

#line 492
    if((u_4->flags_0.x) > 4.5f)
    {

#line 492
        coverage_0 = borderCoverage_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0, (&kernelContext_5)->u_0->gradient_0, (&kernelContext_5)->u_0->colorB_0, int(u_4->inv1_0.w), u_4->inv0_0.w);

#line 492
    }
    else
    {

#line 492
        bool _S120;



        if((u_4->flags_0.x) > 1.5f)
        {

#line 496
            if((u_4->flags_0.x) < 2.5f)
            {

#line 496
                _S120 = true;

#line 496
            }
            else
            {

#line 496
                _S120 = (u_4->flags_0.x) > 3.5f;

#line 496
            }

#line 496
        }
        else
        {

#line 496
            _S120 = false;

#line 496
        }

#line 496
        if(_S120)
        {

            float inside_0 = clamp(0.5f - sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->colorB_0.xy, (&kernelContext_5)->u_0->colorB_0.zw, (&kernelContext_5)->u_0->gradient_0) * u_4->inv0_0.w, 0.0f, 1.0f);
            bool inner_0 = (u_4->flags_0.x) > 3.5f;

            if(inner_0)
            {

#line 502
                coverage_0 = inside_0;

#line 502
            }
            else
            {

#line 502
                if(inside_0 >= 1.0f)
                {

#line 502
                    coverage_0 = 0.0f;

#line 502
                }
                else
                {

#line 502
                    coverage_0 = (1.0f - inside_0) / (1.0f - inside_0 * u_4->flags_0.w);

#line 502
                }

#line 502
            }
            if(coverage_0 <= 0.0f)
            {

#line 503
                discard_fragment();

#line 503
            }
            float shadow_0 = shadowCoverage_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0, u_4->inv1_0.w, u_4->inv0_0.w);
            if(inner_0)
            {

#line 505
                dx_1 = 1.0f - shadow_0;

#line 505
            }
            else
            {

#line 505
                dx_1 = shadow_0;

#line 505
            }

#line 505
            coverage_0 = dx_1 * coverage_0;

#line 496
        }
        else
        {

#line 510
            if((u_4->flags_0.x) > 2.5f)
            {

#line 510
                coverage_0 = sdAnnularSector_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->radii_0.x, (&kernelContext_5)->u_0->rect_0.z, (&kernelContext_5)->u_0->radii_0.y, (&kernelContext_5)->u_0->radii_0.z, (&kernelContext_5)->u_0->radii_0.w);

#line 510
            }
            else
            {



                float d_3 = sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0);
                if((u_4->flags_0.x) > 0.5f)
                {

#line 517
                    _S120 = (u_4->flags_0.x) < 1.5f;

#line 517
                }
                else
                {

#line 517
                    _S120 = false;

#line 517
                }

#line 517
                if(_S120)
                {

#line 517
                    coverage_0 = abs(d_3) - u_4->inv1_0.w / 2.0f;

#line 517
                }
                else
                {

#line 517
                    coverage_0 = d_3;

#line 517
                }

#line 510
            }

#line 510
            coverage_0 = clamp(0.5f - coverage_0 * u_4->inv0_0.w, 0.0f, 1.0f);

#line 496
        }

#line 492
    }

#line 522
    if(coverage_0 <= 0.0f)
    {

#line 522
        discard_fragment();

#line 522
    }



    if((u_4->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 530
            discard_fragment();

#line 530
        }

#line 530
        coverage_0 = coverage_1;

#line 526
    }

#line 536
    float4 _S121 = (&kernelContext_5)->u_0->colorA_0;

#line 536
    float dy_1;

#line 536
    float4 srgb_0;
    if((u_4->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
        {

#line 539
            dx_1 = 0.0f;

#line 539
        }
        else
        {

#line 539
            dx_1 = (_S118 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 539
        }
        if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
        {

#line 540
            dy_1 = 0.0f;

#line 540
        }
        else
        {

#line 540
            dy_1 = (_S119 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 540
        }

#line 540
        float4 _S122 = tableColor_0(sqrt(dx_1 * dx_1 + dy_1 * dy_1), &kernelContext_5);

#line 540
        srgb_0 = _S122;

#line 537
    }
    else
    {



        if((u_4->flags_0.y) > 2.5f)
        {
            float2 axis_0 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 547
                dx_1 = 0.0f;

#line 547
            }
            else
            {

#line 547
                dx_1 = dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_0) / len2_0;

#line 547
            }

#line 547
            float4 _S123 = tableColor_0(dx_1, &kernelContext_5);

#line 547
            srgb_0 = _S123;

#line 543
        }
        else
        {



            if((u_4->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
                {

#line 552
                    dx_1 = 0.0f;

#line 552
                }
                else
                {

#line 552
                    dx_1 = (_S118 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 552
                }
                if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
                {

#line 553
                    dy_1 = 0.0f;

#line 553
                }
                else
                {

#line 553
                    dy_1 = (_S119 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 553
                }

#line 553
                srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f), u_4->flags_0.w);

#line 549
            }
            else
            {

#line 557
                if((u_4->flags_0.y) > 0.5f)
                {
                    float2 axis_1 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
                    float len2_1 = dot(axis_1, axis_1);
                    if(len2_1 <= 0.0f)
                    {

#line 561
                        dx_1 = 0.0f;

#line 561
                    }
                    else
                    {

#line 561
                        dx_1 = clamp(dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 561
                    }

#line 561
                    srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, dx_1, u_4->flags_0.w);

#line 557
                }
                else
                {

#line 557
                    srgb_0 = _S121;

#line 557
                }

#line 549
            }

#line 543
        }

#line 537
    }

#line 567
    float a_2 = srgb_0.w * coverage_0;

#line 567
    pixelOutput_0 _S124 = { float4(srgb_0.xyz * float3(a_2) , a_2) };
    return _S124;
}


#line 53
float srgbToLinear_0(float c_0)
{
    float _S125 = clamp(c_0, 0.0f, 1.0f);

#line 55
    float _S126;
    if(_S125 <= 0.04044999927282333f)
    {

#line 56
        _S126 = _S125 / 12.92000007629394531f;

#line 56
    }
    else
    {

#line 56
        _S126 = pow((_S125 + 0.05499999970197678f) / 1.0549999475479126f, 2.40000009536743164f);

#line 56
    }

#line 56
    return _S126;
}


#line 41
float linearToSrgb_0(float c_1)
{
    float _S127 = clamp(c_1, 0.0f, 1.0f);

#line 43
    float _S128;
    if(_S127 <= 0.00313080009073019f)
    {

#line 44
        _S128 = _S127 * 12.92000007629394531f;

#line 44
    }
    else
    {

#line 44
        _S128 = 1.0549999475479126f * pow(_S127, 0.4166666567325592f) - 0.05499999970197678f;

#line 44
    }

#line 44
    return _S128;
}


#line 64
float glyphCoverage_0(float coverage_2, float3 srgb_1)
{
    float src_0 = linearToSrgb_0(srgbToLinear_0(srgb_1.x) * 0.2125999927520752f + srgbToLinear_0(srgb_1.y) * 0.71520000696182251f + srgbToLinear_0(srgb_1.z) * 0.07220000028610229f);

    float dst_0 = 1.0f - src_0;
    float _S129 = src_0 - dst_0;

#line 69
    if((abs(_S129)) < 0.00390625f)
    {

#line 69
        return coverage_2;
    }
    return clamp((linearToSrgb_0(srgbToLinear_0(src_0) * coverage_2 + srgbToLinear_0(dst_0) * (1.0f - coverage_2)) - dst_0) / _S129, 0.0f, 1.0f);
}


#line 71
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};


#line 575
[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 575
    thread KernelContext_0 kernelContext_6;

#line 575
    (&kernelContext_6)->u_0 = u_5;

#line 575
    (&kernelContext_6)->colorTexture_0 = colorTexture_3;

#line 575
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_3;

#line 575
    (&kernelContext_6)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S130 = pixel_1.x;

#line 579
    float _S131 = pixel_1.y;

#line 579
    float _S132 = _S130 * u_5->inv0_0.x + _S131 * u_5->inv0_0.y + u_5->inv0_0.z;
    float _S133 = _S130 * u_5->inv1_0.x + _S131 * u_5->inv1_0.y + u_5->inv1_0.z;

#line 578
    float2 local_1 = float2(_S132, _S133);

#line 584
    float2 uv_0 = (local_1 - (u_5->rect_0.xy - u_5->rect_0.zw)) / (u_5->rect_0.zw * float2(2.0f) );
    float _S134 = uv_0.x;

#line 585
    bool _S135;

#line 585
    if(_S134 < 0.0f)
    {

#line 585
        _S135 = true;

#line 585
    }
    else
    {

#line 585
        _S135 = _S134 >= 1.0f;

#line 585
    }

#line 585
    if(_S135)
    {

#line 585
        _S135 = true;

#line 585
    }
    else
    {

#line 585
        _S135 = (uv_0.y) < 0.0f;

#line 585
    }

#line 585
    if(_S135)
    {

#line 585
        _S135 = true;

#line 585
    }
    else
    {

#line 585
        _S135 = (uv_0.y) >= 1.0f;

#line 585
    }

#line 585
    if(_S135)
    {

#line 585
        discard_fragment();

#line 585
    }



    int3 _S136 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S134 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 589
    float coverage_3 = (((&kernelContext_6)->coverageTexture_0).read(vec<uint,2>(((_S136)).xy), uint(((_S136)).z)).x);
    if(coverage_3 <= 0.0f)
    {

#line 590
        discard_fragment();

#line 590
    }

#line 597
    float4 _S137 = (&kernelContext_6)->u_0->colorA_0;

#line 597
    float coverage_4;

#line 597
    float dy_2;

#line 597
    float4 srgb_2;
    if(((&kernelContext_6)->u_0->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
        {

#line 600
            coverage_4 = 0.0f;

#line 600
        }
        else
        {

#line 600
            coverage_4 = (_S132 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 600
        }
        if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
        {

#line 601
            dy_2 = 0.0f;

#line 601
        }
        else
        {

#line 601
            dy_2 = (_S133 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 601
        }

#line 601
        float4 _S138 = tableColor_0(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), &kernelContext_6);

#line 601
        srgb_2 = _S138;

#line 598
    }
    else
    {



        if(((&kernelContext_6)->u_0->flags_0.y) > 2.5f)
        {
            float2 axis_2 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
            float len2_2 = dot(axis_2, axis_2);
            if(len2_2 <= 0.0f)
            {

#line 608
                coverage_4 = 0.0f;

#line 608
            }
            else
            {

#line 608
                coverage_4 = dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_2) / len2_2;

#line 608
            }

#line 608
            float4 _S139 = tableColor_0(coverage_4, &kernelContext_6);

#line 608
            srgb_2 = _S139;

#line 604
        }
        else
        {



            if(((&kernelContext_6)->u_0->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
                {

#line 613
                    coverage_4 = 0.0f;

#line 613
                }
                else
                {

#line 613
                    coverage_4 = (_S132 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 613
                }
                if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
                {

#line 614
                    dy_2 = 0.0f;

#line 614
                }
                else
                {

#line 614
                    dy_2 = (_S133 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 614
                }

#line 614
                srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, clamp(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), 0.0f, 1.0f), (&kernelContext_6)->u_0->flags_0.w);

#line 610
            }
            else
            {

#line 618
                if(((&kernelContext_6)->u_0->flags_0.y) > 0.5f)
                {
                    float2 axis_3 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
                    float len2_3 = dot(axis_3, axis_3);
                    if(len2_3 <= 0.0f)
                    {

#line 622
                        coverage_4 = 0.0f;

#line 622
                    }
                    else
                    {

#line 622
                        coverage_4 = clamp(dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_3) / len2_3, 0.0f, 1.0f);

#line 622
                    }

#line 622
                    srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, coverage_4, (&kernelContext_6)->u_0->flags_0.w);

#line 618
                }
                else
                {

#line 618
                    srgb_2 = _S137;

#line 618
                }

#line 610
            }

#line 604
        }

#line 598
    }

#line 628
    if(((&kernelContext_6)->u_0->flags_0.x) > 0.5f)
    {

#line 628
        coverage_4 = glyphCoverage_0(coverage_3, srgb_2.xyz);

#line 628
    }
    else
    {

#line 628
        coverage_4 = coverage_3;

#line 628
    }

    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_5 = coverage_4 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_5 <= 0.0f)
        {

#line 634
            discard_fragment();

#line 634
        }

#line 634
        coverage_4 = coverage_5;

#line 630
    }

#line 637
    float a_3 = srgb_2.w * coverage_4;

#line 637
    pixelOutput_1 _S140 = { float4(srgb_2.xyz * float3(a_3) , a_3) };
    return _S140;
}


#line 638
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 648
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 648
    thread KernelContext_0 kernelContext_7;

#line 648
    (&kernelContext_7)->u_0 = u_6;

#line 648
    (&kernelContext_7)->colorTexture_0 = colorTexture_4;

#line 648
    (&kernelContext_7)->coverageTexture_0 = coverageTexture_4;

#line 648
    (&kernelContext_7)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_6->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_6->gradient_0.xy;

#line 656
    float2 _S141 = float2(half_1.x, - half_1.y);

#line 656
    pixelOutput_2 _S142 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S141))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S141)))) / float4(8.0f)  };

    return _S142;
}


#line 658
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 662
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 662
    thread KernelContext_0 kernelContext_8;

#line 662
    (&kernelContext_8)->u_0 = u_7;

#line 662
    (&kernelContext_8)->colorTexture_0 = colorTexture_5;

#line 662
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_5;

#line 662
    (&kernelContext_8)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_7->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_7->gradient_0.xy;

    float _S143 = half_2.x;

#line 667
    float _S144 = - _S143;
    float _S145 = half_2.y;

#line 668
    float4 _S146 = float4(2.0f) ;



    float _S147 = - _S145;

#line 672
    pixelOutput_3 _S148 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S144 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S144, _S145)))) * _S146 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S145 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S143, _S145)))) * _S146 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S143 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S143, _S147)))) * _S146 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S147 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S144, _S147)))) * _S146) / float4(12.0f)  };


    return _S148;
}


#line 675
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 685
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 685
    thread KernelContext_0 kernelContext_9;

#line 685
    (&kernelContext_9)->u_0 = u_8;

#line 685
    (&kernelContext_9)->colorTexture_0 = colorTexture_6;

#line 685
    (&kernelContext_9)->coverageTexture_0 = coverageTexture_6;

#line 685
    (&kernelContext_9)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S149 = pixel_2.x;

#line 689
    float _S150 = pixel_2.y;



    float2 uv_3 = (float2(_S149 * u_8->inv0_0.x + _S150 * u_8->inv0_0.y + u_8->inv0_0.z, _S149 * u_8->inv1_0.x + _S150 * u_8->inv1_0.y + u_8->inv1_0.z) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S151 = uv_3.x;

#line 694
    bool _S152;

#line 694
    if(_S151 < 0.0f)
    {

#line 694
        _S152 = true;

#line 694
    }
    else
    {

#line 694
        _S152 = _S151 >= 1.0f;

#line 694
    }

#line 694
    if(_S152)
    {

#line 694
        _S152 = true;

#line 694
    }
    else
    {

#line 694
        _S152 = (uv_3.y) < 0.0f;

#line 694
    }

#line 694
    if(_S152)
    {

#line 694
        _S152 = true;

#line 694
    }
    else
    {

#line 694
        _S152 = (uv_3.y) >= 1.0f;

#line 694
    }

#line 694
    if(_S152)
    {

#line 694
        discard_fragment();

#line 694
    }



    int3 _S153 = int3(min(int((&kernelContext_9)->u_0->gradient_0.x) - int(1), int(_S151 * (&kernelContext_9)->u_0->gradient_0.x)), min(int((&kernelContext_9)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_9)->u_0->gradient_0.y)), int(0));

#line 698
    float4 texel_0 = (((&kernelContext_9)->colorTexture_0).read(vec<uint,2>(((_S153)).xy), uint(((_S153)).z)));

    float alpha_0 = (&kernelContext_9)->u_0->colorA_0.w;

#line 700
    float alpha_1;
    if(((&kernelContext_9)->u_0->flags_0.z) > 0.5f)
    {

#line 701
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_9)->u_0->clipRect_0.xy, (&kernelContext_9)->u_0->clipRect_0.zw, (&kernelContext_9)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 701
    }
    else
    {

#line 701
        alpha_1 = alpha_0;

#line 701
    }

#line 706
    if(alpha_1 <= 0.0f)
    {

#line 706
        discard_fragment();

#line 706
    }

#line 706
    pixelOutput_4 _S154 = { texel_0 * float4(alpha_1)  };

    return _S154;
}


#line 47
float3 linearToSrgb3_0(float3 c_2)
{
    return float3(linearToSrgb_0(c_2.x), linearToSrgb_0(c_2.y), linearToSrgb_0(c_2.z));
}


#line 49
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};


#line 716
[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 716
    thread KernelContext_0 kernelContext_10;

#line 716
    (&kernelContext_10)->u_0 = u_9;

#line 716
    (&kernelContext_10)->colorTexture_0 = colorTexture_7;

#line 716
    (&kernelContext_10)->coverageTexture_0 = coverageTexture_7;

#line 716
    (&kernelContext_10)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S155 = pixel_3.x;

#line 720
    float _S156 = pixel_3.y;



    float2 uv_4 = (float2(_S155 * u_9->inv0_0.x + _S156 * u_9->inv0_0.y + u_9->inv0_0.z, _S155 * u_9->inv1_0.x + _S156 * u_9->inv1_0.y + u_9->inv1_0.z) - (u_9->rect_0.xy - u_9->rect_0.zw)) / (u_9->rect_0.zw * float2(2.0f) );
    float _S157 = uv_4.x;

#line 725
    bool _S158;

#line 725
    if(_S157 < 0.0f)
    {

#line 725
        _S158 = true;

#line 725
    }
    else
    {

#line 725
        _S158 = _S157 >= 1.0f;

#line 725
    }

#line 725
    if(_S158)
    {

#line 725
        _S158 = true;

#line 725
    }
    else
    {

#line 725
        _S158 = (uv_4.y) < 0.0f;

#line 725
    }

#line 725
    if(_S158)
    {

#line 725
        _S158 = true;

#line 725
    }
    else
    {

#line 725
        _S158 = (uv_4.y) >= 1.0f;

#line 725
    }

#line 725
    if(_S158)
    {

#line 725
        discard_fragment();

#line 725
    }



    int3 _S159 = int3(min(int((&kernelContext_10)->u_0->gradient_0.x) - int(1), int(_S157 * (&kernelContext_10)->u_0->gradient_0.x)), min(int((&kernelContext_10)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_10)->u_0->gradient_0.y)), int(0));

#line 729
    float4 texel_1 = (((&kernelContext_10)->colorTexture_0).read(vec<uint,2>(((_S159)).xy), uint(((_S159)).z)));

#line 729
    float coverage_6;


    if(((&kernelContext_10)->u_0->flags_0.z) > 0.5f)
    {

#line 732
        coverage_6 = clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_10)->u_0->clipRect_0.xy, (&kernelContext_10)->u_0->clipRect_0.zw, (&kernelContext_10)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 732
    }
    else
    {

#line 732
        coverage_6 = 1.0f;

#line 732
    }

#line 738
    float a_4 = texel_1.w * coverage_6;
    if(a_4 <= 0.0f)
    {

#line 739
        discard_fragment();

#line 739
    }

#line 739
    pixelOutput_5 _S160 = { float4(linearToSrgb3_0(texel_1.xyz) * float3(a_4) , a_4) };
    return _S160;
}


#line 747
float tileTexel_0(float offset_0, float period_1, float extent_0, float repeats_0, float size_0)
{

#line 747
    bool _S161;

    if(!(period_1 > 0.0f))
    {

#line 749
        _S161 = true;

#line 749
    }
    else
    {

#line 749
        _S161 = !(extent_0 > 0.0f);

#line 749
    }

#line 749
    if(_S161)
    {

#line 749
        _S161 = true;

#line 749
    }
    else
    {

#line 749
        _S161 = size_0 <= 0.0f;

#line 749
    }

#line 749
    if(_S161)
    {

#line 749
        return -1.0f;
    }

#line 750
    float cell_0 = floor(offset_0 / period_1);
    float within_0 = offset_0 - cell_0 * period_1;

#line 751
    float cell_1;

#line 751
    float within_1;


    if(within_0 < 0.0f)
    {

#line 754
        float within_2 = within_0 + period_1;

#line 754
        cell_1 = cell_0 - 1.0f;

#line 754
        within_1 = within_2;

#line 754
    }
    else
    {

#line 755
        if(within_0 >= period_1)
        {

#line 755
            float within_3 = within_0 - period_1;

#line 755
            cell_1 = cell_0 + 1.0f;

#line 755
            within_1 = within_3;

#line 755
        }
        else
        {

#line 755
            cell_1 = cell_0;

#line 755
            within_1 = within_0;

#line 755
        }

#line 754
    }

    if(repeats_0 < 0.5f)
    {

#line 756
        _S161 = cell_1 != 0.0f;

#line 756
    }
    else
    {

#line 756
        _S161 = false;

#line 756
    }

#line 756
    if(_S161)
    {

#line 756
        return -1.0f;
    }

#line 757
    if(within_1 >= extent_0)
    {

#line 757
        _S161 = extent_0 < period_1;

#line 757
    }
    else
    {

#line 757
        _S161 = false;

#line 757
    }

#line 757
    if(_S161)
    {

#line 757
        return -1.0f;
    }

#line 758
    return min(within_1 / extent_0, 1.0f) * size_0;
}


#line 767
int tileIndex_0(int index_3, int size_1, float wraps_0)
{
    if(wraps_0 < 0.5f)
    {

#line 769
        return clamp(index_3, int(0), size_1 - int(1));
    }

#line 769
    int _S162;
    if(index_3 < int(0))
    {

#line 770
        int _S163 = size_1 - int(1);

#line 770
        int _S164 = (int(-1) - index_3) % size_1;

#line 770
        _S162 = _S163 - _S164;

#line 770
    }
    else
    {

#line 770
        int _S165 = index_3 % size_1;

#line 770
        _S162 = _S165;

#line 770
    }

#line 770
    return _S162;
}


float4 tileTexelPremultiplied_0(int x_1, int y_1, KernelContext_0 thread* kernelContext_11)
{
    int3 _S166 = int3(x_1, y_1, int(0));

#line 776
    float4 texel_2 = ((kernelContext_11->colorTexture_0).read(vec<uint,2>(((_S166)).xy), uint(((_S166)).z)));
    float _S167 = texel_2.w;

#line 777
    return float4(texel_2.xyz * float3(_S167) , _S167);
}


#line 777
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 789
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_10 [[buffer(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 789
    thread KernelContext_0 kernelContext_12;

#line 789
    (&kernelContext_12)->u_0 = u_10;

#line 789
    (&kernelContext_12)->colorTexture_0 = colorTexture_8;

#line 789
    (&kernelContext_12)->coverageTexture_0 = coverageTexture_8;

#line 789
    (&kernelContext_12)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S168 = pixel_4.x;

#line 793
    float _S169 = pixel_4.y;

#line 793
    float _S170 = _S168 * u_10->inv0_0.x + _S169 * u_10->inv0_0.y + u_10->inv0_0.z;
    float _S171 = _S168 * u_10->inv1_0.x + _S169 * u_10->inv1_0.y + u_10->inv1_0.z;



    float2 inside_1 = (float2(_S170, _S171) - (u_10->rect_0.xy - u_10->rect_0.zw)) / (u_10->rect_0.zw * float2(2.0f) );
    float _S172 = inside_1.x;

#line 799
    bool _S173;

#line 799
    if(_S172 < 0.0f)
    {

#line 799
        _S173 = true;

#line 799
    }
    else
    {

#line 799
        _S173 = _S172 >= 1.0f;

#line 799
    }

#line 799
    if(_S173)
    {

#line 799
        _S173 = true;

#line 799
    }
    else
    {

#line 799
        _S173 = (inside_1.y) < 0.0f;

#line 799
    }

#line 799
    if(_S173)
    {

#line 799
        _S173 = true;

#line 799
    }
    else
    {

#line 799
        _S173 = (inside_1.y) >= 1.0f;

#line 799
    }

#line 799
    if(_S173)
    {

#line 799
        discard_fragment();

#line 799
    }

    float x_2 = tileTexel_0(_S170 - (&kernelContext_12)->u_0->radii_0.x, (&kernelContext_12)->u_0->radii_0.z, (&kernelContext_12)->u_0->colorA_0.x, (&kernelContext_12)->u_0->colorB_0.x, (&kernelContext_12)->u_0->gradient_0.x);
    if(x_2 < 0.0f)
    {

#line 802
        discard_fragment();

#line 802
    }
    float y_2 = tileTexel_0(_S171 - (&kernelContext_12)->u_0->radii_0.y, (&kernelContext_12)->u_0->radii_0.w, (&kernelContext_12)->u_0->colorA_0.y, (&kernelContext_12)->u_0->colorB_0.y, (&kernelContext_12)->u_0->gradient_0.y);
    if(y_2 < 0.0f)
    {

#line 804
        discard_fragment();

#line 804
    }

    int width_6 = int((&kernelContext_12)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_12)->u_0->gradient_0.y);
    float fx_0 = x_2 - 0.5f;
    float fy_0 = y_2 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S174 = int(x0_0);

#line 814
    int left_5 = tileIndex_0(_S174, width_6, (&kernelContext_12)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S174 + int(1), width_6, (&kernelContext_12)->u_0->colorB_0.z);
    int _S175 = int(y0_0);

#line 816
    int top_5 = tileIndex_0(_S175, height_0, (&kernelContext_12)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S175 + int(1), height_0, (&kernelContext_12)->u_0->colorB_0.w);

#line 817
    float4 _S176 = tileTexelPremultiplied_0(left_5, top_5, &kernelContext_12);

#line 817
    float4 _S177 = tileTexelPremultiplied_0(right_0, top_5, &kernelContext_12);
    float4 _S178 = float4(ax_0) ;

#line 818
    float4 above_0 = mix(_S176, _S177, _S178);

#line 818
    float4 _S179 = tileTexelPremultiplied_0(left_5, bottom_0, &kernelContext_12);

#line 818
    float4 _S180 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_12);

    float4 filtered_0 = mix(above_0, mix(_S179, _S180, _S178), float4(ay_0) );

    float coverage_7 = (&kernelContext_12)->u_0->colorA_0.w;

#line 822
    float coverage_8;
    if(((&kernelContext_12)->u_0->flags_0.z) > 0.5f)
    {

#line 823
        coverage_8 = coverage_7 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_12)->u_0->clipRect_0.xy, (&kernelContext_12)->u_0->clipRect_0.zw, (&kernelContext_12)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 823
    }
    else
    {

#line 823
        coverage_8 = coverage_7;

#line 823
    }

#line 829
    float _S181 = filtered_0.w;

#line 829
    if(_S181 <= 0.0f)
    {

#line 829
        discard_fragment();

#line 829
    }

#line 829
    float3 _S182 = float3(_S181) ;


    float4 result_0 = float4(linearToSrgb3_0(filtered_0.xyz / _S182) * _S182, _S181) * float4(coverage_8) ;
    if((result_0.w) <= 0.0f)
    {

#line 833
        discard_fragment();

#line 833
    }

#line 833
    pixelOutput_6 _S183 = { result_0 };
    return _S183;
}


#line 846
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_13)
{

#line 846
    float dx_2;

    if((kernelContext_13->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_13->u_0->gradient_0.xy;

#line 850
        bool beyond_0;



        if((kernelContext_13->u_0->gradient_0.z) > 0.0f)
        {

#line 854
            float _S184 = clamp(offset_1.x / kernelContext_13->u_0->gradient_0.z, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 854
            beyond_0 = false;

#line 854
            dx_2 = _S184;

#line 854
        }
        else
        {

#line 854
            beyond_0 = (offset_1.x) != 0.0f;

#line 854
            dx_2 = 0.0f;

#line 854
        }

#line 854
        float dy_3;
        if((kernelContext_13->u_0->gradient_0.w) > 0.0f)
        {

#line 855
            dy_3 = clamp(offset_1.y / kernelContext_13->u_0->gradient_0.w, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 855
        }
        else
        {

#line 855
            if((offset_1.y) != 0.0f)
            {

#line 855
                beyond_0 = true;

#line 855
            }

#line 855
            dy_3 = 0.0f;

#line 855
        }
        if(beyond_0)
        {

#line 856
            dx_2 = 9.9999998430674944e+17f;

#line 856
        }
        else
        {

#line 856
            dx_2 = min(sqrt(dx_2 * dx_2 + dy_3 * dy_3), 9.9999998430674944e+17f);

#line 856
        }

#line 856
        return dx_2;
    }
    float2 axis_4 = kernelContext_13->u_0->gradient_0.zw - kernelContext_13->u_0->gradient_0.xy;
    float len2_4 = dot(axis_4, axis_4);
    if(len2_4 <= 0.0f)
    {

#line 860
        dx_2 = 0.0f;

#line 860
    }
    else
    {

#line 860
        dx_2 = clamp(dot(local_2 - kernelContext_13->u_0->gradient_0.xy, axis_4) / len2_4, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 860
    }

#line 860
    return dx_2;
}


#line 871
float maskStopOpacity_0(int index_4, KernelContext_0 thread* kernelContext_14)
{
    int width_7 = int(kernelContext_14->u_0->colorB_0.x);
    int _S185 = index_4 % width_7;

#line 874
    int _S186 = int(kernelContext_14->u_0->colorB_0.y);

#line 874
    int _S187 = index_4 / width_7;

#line 874
    int3 _S188 = int3(_S185, _S186 + _S187, int(0));

#line 874
    return ((kernelContext_14->coverageTexture_0).read(vec<uint,2>(((_S188)).xy), uint(((_S188)).z)).x);
}


#line 865
float maskStopOffset_0(int index_5, KernelContext_0 thread* kernelContext_15)
{
    int width_8 = int(kernelContext_15->u_0->colorB_0.x);
    int _S189 = index_5 % width_8;

#line 868
    int _S190 = index_5 / width_8;

#line 868
    int3 _S191 = int3(_S189, _S190, int(0));

#line 868
    return ((kernelContext_15->coverageTexture_0).read(vec<uint,2>(((_S191)).xy), uint(((_S191)).z)).x);
}


#line 882
float maskOpacity_0(float t_5, KernelContext_0 thread* kernelContext_16)
{
    int count_1 = int(kernelContext_16->u_0->flags_0.w);
    if(t_5 != t_5)
    {

#line 885
        float _S192 = maskStopOpacity_0(count_1 - int(1), kernelContext_16);

#line 885
        return _S192;
    }

#line 885
    int low_1 = int(0);

#line 885
    int high_1 = count_1;


    for(;;)
    {

#line 888
        if(low_1 < high_1)
        {
        }
        else
        {

#line 888
            break;
        }
        int middle_1 = (low_1 + high_1) / int(2);

#line 890
        float _S193 = maskStopOffset_0(middle_1, kernelContext_16);
        if(_S193 <= t_5)
        {

#line 891
            low_1 = middle_1 + int(1);

#line 891
        }
        else
        {

#line 891
            high_1 = middle_1;

#line 891
        }

#line 888
    }

#line 893
    int at_2 = low_1 - int(1);
    if(at_2 < int(0))
    {

#line 894
        float _S194 = maskStopOpacity_0(int(0), kernelContext_16);

#line 894
        return _S194;
    }

#line 895
    int _S195 = count_1 - int(1);

#line 895
    if(at_2 == _S195)
    {

#line 895
        float _S196 = maskStopOpacity_0(_S195, kernelContext_16);

#line 895
        return _S196;
    }

#line 895
    float _S197 = maskStopOffset_0(at_2, kernelContext_16);

    int _S198 = at_2 + int(1);

#line 897
    float _S199 = maskStopOffset_0(_S198, kernelContext_16);

#line 897
    float _S200 = maskStopOpacity_0(at_2, kernelContext_16);

#line 897
    float _S201 = maskStopOpacity_0(_S198, kernelContext_16);


    return _S200 + (_S201 - _S200) * saturate((t_5 - _S197) / (_S199 - _S197));
}


#line 900
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 911
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_11 [[buffer(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 911
    thread KernelContext_0 kernelContext_17;

#line 911
    (&kernelContext_17)->u_0 = u_11;

#line 911
    (&kernelContext_17)->colorTexture_0 = colorTexture_9;

#line 911
    (&kernelContext_17)->coverageTexture_0 = coverageTexture_9;

#line 911
    (&kernelContext_17)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S202 = pixel_5.x;

#line 915
    float _S203 = pixel_5.y;

#line 914
    float2 local_3 = float2(_S202 * u_11->inv0_0.x + _S203 * u_11->inv0_0.y + u_11->inv0_0.z, _S202 * u_11->inv1_0.x + _S203 * u_11->inv1_0.y + u_11->inv1_0.z);

#line 920
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_11->rect_0.xy, u_11->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_11->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 921
        discard_fragment();

#line 921
    }

    int3 _S204 = int3(int2(pixel_5), int(0));

#line 923
    float4 texel_3 = (((&kernelContext_17)->colorTexture_0).read(vec<uint,2>(((_S204)).xy), uint(((_S204)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 924
        discard_fragment();

#line 924
    }

    float _S205 = (&kernelContext_17)->u_0->colorA_0.w * edge_0;

#line 926
    float _S206 = maskParameter_0(local_3, &kernelContext_17);

#line 926
    float _S207 = maskOpacity_0(_S206, &kernelContext_17);

#line 926
    float alpha_2 = _S205 * _S207;

#line 926
    float alpha_3;
    if(((&kernelContext_17)->u_0->flags_0.z) > 0.5f)
    {

#line 927
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_17)->u_0->clipRect_0.xy, (&kernelContext_17)->u_0->clipRect_0.zw, (&kernelContext_17)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 927
    }
    else
    {

#line 927
        alpha_3 = alpha_2;

#line 927
    }

#line 934
    if(!(alpha_3 > 0.0f))
    {

#line 934
        discard_fragment();

#line 934
    }

#line 934
    pixelOutput_7 _S208 = { texel_3 * float4(min(alpha_3, 1.0f))  };

    return _S208;
}

