package com.jkjakub1.r34downloader

import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.TextView
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.recyclerview.widget.LinearLayoutManager
import androidx.recyclerview.widget.RecyclerView
import com.jkjakub1.r34downloader.data.DownloadLogService
import java.text.SimpleDateFormat
import java.util.Locale

class LogsActivity : AppCompatActivity() {

    private lateinit var logCount: TextView
    private lateinit var logStatus: TextView
    private lateinit var recyclerView: RecyclerView
    private lateinit var refreshButton: Button
    private lateinit var clearButton: Button
    private lateinit var adapter: LogAdapter

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_logs)

        logCount = findViewById(R.id.log_count)
        logStatus = findViewById(R.id.log_status)
        recyclerView = findViewById(R.id.log_list)
        refreshButton = findViewById(R.id.btn_refresh)
        clearButton = findViewById(R.id.btn_clear)

        adapter = LogAdapter()
        recyclerView.layoutManager = LinearLayoutManager(this)
        recyclerView.adapter = adapter

        refreshButton.setOnClickListener { refreshLogs() }
        clearButton.setOnClickListener { clearLogs() }

        refreshLogs()
    }

    private fun refreshLogs() {
        val logs = DownloadLogService.getAllLogs()
        adapter.submitLogs(logs)
        logCount.text = "${logs.size} ${if (logs.size == 1) "entry" else "entries"}"
        logStatus.text = "History updated."
    }

    private fun clearLogs() {
        AlertDialog.Builder(this)
            .setTitle("Clear Logs")
            .setMessage("Are you sure you want to clear all logs?")
            .setPositiveButton("Yes") { _, _ ->
                DownloadLogService.clearLogs()
                refreshLogs()
                logStatus.text = "Logs cleared."
            }
            .setNegativeButton("No", null)
            .show()
    }
}

class LogAdapter : RecyclerView.Adapter<LogAdapter.ViewHolder>() {

    private val items = mutableListOf<com.jkjakub1.r34downloader.data.DownloadLogEntry>()
    private val formatter = SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.getDefault())

    class ViewHolder(view: android.view.View) : RecyclerView.ViewHolder(view) {
        val id: TextView = view.findViewById(R.id.log_id)
        val type: TextView = view.findViewById(R.id.log_type)
        val status: TextView = view.findViewById(R.id.log_status_name)
        val meta: TextView = view.findViewById(R.id.log_meta)
    }

    override fun onCreateViewHolder(parent: android.view.ViewGroup, viewType: Int): ViewHolder {
        val view = android.view.LayoutInflater.from(parent.context)
            .inflate(R.layout.item_log, parent, false)
        return ViewHolder(view)
    }

    override fun onBindViewHolder(holder: ViewHolder, position: Int) {
        val entry = items[position]
        holder.id.text = entry.id.orEmpty()
        holder.type.text = entry.type.orEmpty()
        holder.status.text = entry.status.orEmpty()
        val color = when (entry.status?.lowercase()) {
            "downloaded" -> R.color.good
            "failed" -> R.color.danger
            else -> R.color.muted
        }
        holder.status.setTextColor(holder.status.context.getColor(color))
        holder.meta.text = String.format(
            Locale.getDefault(),
            "%.2fs  ·  %.2f MB  ·  %s",
            entry.duration,
            entry.fileSizeMB,
            formatter.format(entry.timestamp)
        )
    }

    override fun getItemCount(): Int = items.size

    fun submitLogs(newLogs: List<com.jkjakub1.r34downloader.data.DownloadLogEntry>) {
        items.clear()
        items.addAll(newLogs)
        notifyDataSetChanged()
    }
}
