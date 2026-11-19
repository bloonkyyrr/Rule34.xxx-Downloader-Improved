package com.jkjakub1.r34downloader

import android.content.Intent
import android.os.Bundle
import android.text.Editable
import android.text.TextWatcher
import android.widget.Button
import android.widget.CheckBox
import android.widget.EditText
import android.widget.SeekBar
import android.widget.TextView
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import com.jkjakub1.r34downloader.data.Settings
import java.text.DecimalFormat

class SelectionActivity : AppCompatActivity() {

    companion object {
        const val EXTRA_MAX = "max_count"
    }

    private var maxCount: Int = 1
    private lateinit var availableText: TextView
    private lateinit var maxText: TextView
    private lateinit var downloadAll: CheckBox
    private lateinit var countInput: EditText
    private lateinit var qtySeek: SeekBar
    private lateinit var skipNote: TextView
    private lateinit var imagesCheck: CheckBox
    private lateinit var gifCheck: CheckBox
    private lateinit var videoCheck: CheckBox
    private lateinit var continueButton: Button
    private lateinit var cancelButton: Button

    private var updatingFromSeek = false
    private var updatingFromText = false

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_selection)

        maxCount = intent.getIntExtra(EXTRA_MAX, 1).coerceAtLeast(1)

        availableText = findViewById(R.id.available_text)
        maxText = findViewById(R.id.max_text)
        downloadAll = findViewById(R.id.download_all)
        countInput = findViewById(R.id.count_input)
        qtySeek = findViewById(R.id.qty_seek)
        skipNote = findViewById(R.id.skip_note)
        imagesCheck = findViewById(R.id.check_images)
        gifCheck = findViewById(R.id.check_gif)
        videoCheck = findViewById(R.id.check_video)
        continueButton = findViewById(R.id.btn_continue)
        cancelButton = findViewById(R.id.btn_cancel)

        availableText.text = "${DecimalFormat("#,###").format(maxCount)} posts available."
        maxText.text = "Maximum"

        qtySeek.max = maxCount
        qtySeek.progress = 1
        countInput.setText("1")

        downloadAll.isChecked = false
        imagesCheck.isChecked = true
        gifCheck.isChecked = true
        videoCheck.isChecked = true

        qtySeek.setOnSeekBarChangeListener(object : SeekBar.OnSeekBarChangeListener {
            override fun onProgressChanged(seekBar: SeekBar?, progress: Int, fromUser: Boolean) {
                if (fromUser) {
                    val value = progress.coerceAtLeast(1)
                    updatingFromSeek = true
                    countInput.setText(value.toString())
                    updatingFromSeek = false
                }
            }

            override fun onStartTrackingTouch(seekBar: SeekBar?) {}
            override fun onStopTrackingTouch(seekBar: SeekBar?) {}
        })

        countInput.addTextChangedListener(object : TextWatcher {
            override fun beforeTextChanged(s: CharSequence?, start: Int, count: Int, after: Int) {}
            override fun onTextChanged(s: CharSequence?, start: Int, before: Int, count: Int) {}
            override fun afterTextChanged(s: Editable?) {
                if (updatingFromSeek) return
                val value = s?.toString()?.toIntOrNull()?.coerceIn(1, maxCount) ?: 1
                updatingFromText = true
                if (qtySeek.progress != value) qtySeek.progress = value
                updatingFromText = false
            }
        })

        val mediaListener = {
            skipNote.visibility = if (imagesCheck.isChecked && gifCheck.isChecked && videoCheck.isChecked) {
                android.view.View.GONE
            } else {
                android.view.View.VISIBLE
            }
        }
        imagesCheck.setOnCheckedChangeListener { _, _ -> mediaListener() }
        gifCheck.setOnCheckedChangeListener { _, _ -> mediaListener() }
        videoCheck.setOnCheckedChangeListener { _, _ -> mediaListener() }

        downloadAll.setOnCheckedChangeListener { _, checked ->
            qtySeek.isEnabled = !checked
            countInput.isEnabled = !checked
        }

        continueButton.setOnClickListener {
            Settings.limit = if (downloadAll.isChecked) {
                maxCount
            } else {
                (countInput.text.toString().toIntOrNull() ?: 1).coerceIn(1, maxCount)
            }
            Settings.images = imagesCheck.isChecked
            Settings.gif = gifCheck.isChecked
            Settings.video = videoCheck.isChecked
            setResult(RESULT_OK)
            finish()
        }

        cancelButton.setOnClickListener {
            setResult(RESULT_CANCELED)
            finish()
        }
    }

    override fun onBackPressed() {
        setResult(RESULT_CANCELED)
        super.onBackPressed()
    }
}
